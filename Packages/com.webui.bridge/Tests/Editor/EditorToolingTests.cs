using System;
using NUnit.Framework;
using WebUIBridge.Runtime.Security;

namespace WebUIBridge.Tests
{
    [TestFixture]
    public class EditorToolingTests
    {
        [Test]
        public void SecuritySanitizer_StripsUnsafeInlineScripts_WhenRestricted()
        {
            string htmlWithScript = "<div><h1>Title</h1><script>alert('hack');</script></div>";
            string sanitized = WebUISecuritySanitizer.SanitizeHTML(htmlWithScript, allowInlineScripts: false);

            Assert.That(sanitized.Contains("<script>"), Is.False);
            Assert.That(sanitized.Contains("alert"), Is.False);
            Assert.That(sanitized.Contains("Title"), Is.True);
        }

        [Test]
        public void SecuritySanitizer_BlocksPathTraversalAttacks()
        {
            string basePath = @"C:\MyProject\Assets";
            string validPath = @"UI\index.html";
            string invalidPath = @"..\..\..\Windows\System32\cmd.exe";

            string sanitizedValid = WebUISecuritySanitizer.SanitizePath(basePath, validPath);
            Assert.That(sanitizedValid, Is.Not.Null);

            Assert.Throws<UnauthorizedAccessException>(() =>
            {
                WebUISecuritySanitizer.SanitizePath(basePath, invalidPath);
            });
        }
    }
}
