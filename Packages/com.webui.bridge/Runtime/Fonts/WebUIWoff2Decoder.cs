using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace WebUIBridge.Runtime.Fonts
{
    public static class WebUIWoff2Decoder
    {
        private static readonly uint WOFF2_SIGNATURE = 0x774F4632; // 'wOF2'

        private static readonly string[] KNOWN_TABLE_TAGS = new string[]
        {
            "cmap", "head", "hhea", "hmtx", "maxp", "name", "OS/2", "post", "cvt ", "fpgm",
            "glyf", "loca", "prep", "CFF ", "VORG", "hdmx", "gasp", "CBDT", "CBLC", "sbix",
            "BASE", "GDEF", "GPOS", "GSUB", "JSTF", "MATH", "CBDT", "CBLC", "COLR", "CPAL",
            "SVG ", "ebdt", "eblc", "gasp", "hdmx", "kern", "LTSH", "PCLT", "VDMX", "vhea",
            "vmtx", "bsln", "feat", "lcar", "morx", "opbd", "prop", "Zapf", "bdat", "bloc", "bhed"
        };

        public static bool IsWoff2(byte[] data)
        {
            if (data == null || data.Length < 4) return false;
            uint sig = ((uint)data[0] << 24) | ((uint)data[1] << 16) | ((uint)data[2] << 8) | (uint)data[3];
            return sig == WOFF2_SIGNATURE;
        }

        public static byte[]? DecompressWoff2ToTtf(byte[] woff2Data)
        {
            if (!IsWoff2(woff2Data)) return null;

            try
            {
                using var ms = new MemoryStream(woff2Data);
                using var br = new BinaryReader(ms);

                uint signature = ReadUInt32BE(br);
                uint flavor = ReadUInt32BE(br); // e.g. 0x00010000 or 'OTTO'
                uint length = ReadUInt32BE(br);
                ushort numTables = ReadUInt16BE(br);
                ushort reserved = ReadUInt16BE(br);
                uint totalSfntSize = ReadUInt32BE(br);
                uint totalCompressedSize = ReadUInt32BE(br);
                ushort majorVersion = ReadUInt16BE(br);
                ushort minorVersion = ReadUInt16BE(br);
                uint metaOffset = ReadUInt32BE(br);
                uint metaLength = ReadUInt32BE(br);
                uint metaOrigLength = ReadUInt32BE(br);
                uint privOffset = ReadUInt32BE(br);
                uint privLength = ReadUInt32BE(br);

                List<Woff2Table> tables = new List<Woff2Table>();
                for (int i = 0; i < numTables; i++)
                {
                    byte flags = br.ReadByte();
                    byte tagIndex = (byte)(flags & 0x3F);
                    string tag;
                    if (tagIndex < KNOWN_TABLE_TAGS.Length)
                    {
                        tag = KNOWN_TABLE_TAGS[tagIndex];
                    }
                    else
                    {
                        byte[] tagBytes = br.ReadBytes(4);
                        tag = Encoding.ASCII.GetString(tagBytes);
                    }

                    uint origLength = ReadBase128(br);
                    uint transformLength = origLength;
                    byte transformVersion = (byte)((flags & 0xC0) >> 6);
                    if (transformVersion != 3 && (tag == "glyf" || tag == "loca"))
                    {
                        transformLength = ReadBase128(br);
                    }

                    tables.Add(new Woff2Table
                    {
                        Tag = tag,
                        OrigLength = origLength,
                        TransformLength = transformLength,
                        Flags = flags
                    });
                }

                // Decompress Brotli data stream
                int compressedHeaderSize = (int)ms.Position;
                int compressedDataSize = woff2Data.Length - compressedHeaderSize;

                byte[] decompressedStream;
                using (var compressedMs = new MemoryStream(woff2Data, compressedHeaderSize, compressedDataSize))
                using (var brotliStream = new BrotliStream(compressedMs, CompressionMode.Decompress))
                using (var outMs = new MemoryStream())
                {
                    brotliStream.CopyTo(outMs);
                    decompressedStream = outMs.ToArray();
                }

                // Build output TTF / SFNT binary structure
                using var ttfMs = new MemoryStream((int)totalSfntSize);
                using var bw = new BinaryWriter(ttfMs);

                // Write SFNT Header
                WriteUInt32BE(bw, flavor == 0 ? 0x00010000 : flavor);
                WriteUInt16BE(bw, numTables);
                ushort searchRange = (ushort)(16 * MaxPowerOf2(numTables));
                ushort entrySelector = (ushort)Log2(MaxPowerOf2(numTables));
                ushort rangeShift = (ushort)(numTables * 16 - searchRange);
                WriteUInt16BE(bw, searchRange);
                WriteUInt16BE(bw, entrySelector);
                WriteUInt16BE(bw, rangeShift);

                // Calculate Table Directory Offsets
                uint offset = (uint)(12 + numTables * 16);
                int decompressedOffset = 0;

                foreach (var table in tables)
                {
                    table.Offset = offset;
                    byte[] tagBytes = Encoding.ASCII.GetBytes(table.Tag.PadRight(4).Substring(0, 4));
                    bw.Write(tagBytes);
                    WriteUInt32BE(bw, 0); // Checksum calculated later
                    WriteUInt32BE(bw, offset);
                    WriteUInt32BE(bw, table.OrigLength);

                    offset += Pad4(table.OrigLength);
                }

                // Write Table Data
                foreach (var table in tables)
                {
                    int copyLen = (int)Math.Min(table.TransformLength, decompressedStream.Length - decompressedOffset);
                    if (copyLen > 0)
                    {
                        bw.Write(decompressedStream, decompressedOffset, copyLen);
                        decompressedOffset += copyLen;

                        int pad = (int)(Pad4(table.OrigLength) - table.OrigLength);
                        for (int p = 0; p < pad; p++) bw.Write((byte)0);
                    }
                }

                return ttfMs.ToArray();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[WebUIWoff2Decoder] WOFF2 decompress exception: {ex.Message}");
                return null;
            }
        }

        private class Woff2Table
        {
            public string Tag = "";
            public uint OrigLength;
            public uint TransformLength;
            public byte Flags;
            public uint Offset;
        }

        private static uint ReadUInt32BE(BinaryReader br)
        {
            byte[] b = br.ReadBytes(4);
            return ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | (uint)b[3];
        }

        private static ushort ReadUInt16BE(BinaryReader br)
        {
            byte[] b = br.ReadBytes(2);
            return (ushort)(((ushort)b[0] << 8) | (ushort)b[1]);
        }

        private static void WriteUInt32BE(BinaryWriter bw, uint val)
        {
            bw.Write((byte)((val >> 24) & 0xFF));
            bw.Write((byte)((val >> 16) & 0xFF));
            bw.Write((byte)((val >> 8) & 0xFF));
            bw.Write((byte)(val & 0xFF));
        }

        private static void WriteUInt16BE(BinaryWriter bw, ushort val)
        {
            bw.Write((byte)((val >> 8) & 0xFF));
            bw.Write((byte)(val & 0xFF));
        }

        private static uint ReadBase128(BinaryReader br)
        {
            uint result = 0;
            for (int i = 0; i < 5; i++)
            {
                byte code = br.ReadByte();
                result = (result << 7) | (uint)(code & 0x7F);
                if ((code & 0x80) == 0) return result;
            }
            return result;
        }

        private static uint Pad4(uint val) => (val + 3u) & ~3u;
        private static int MaxPowerOf2(int val) { int p = 1; while (p * 2 <= val) p *= 2; return p; }
        private static int Log2(int val) { int r = 0; while ((val >>= 1) > 0) r++; return r; }
    }
}
