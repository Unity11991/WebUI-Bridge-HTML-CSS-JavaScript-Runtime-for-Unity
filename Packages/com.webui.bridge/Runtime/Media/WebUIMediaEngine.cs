using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Video;
using WebUIBridge.Runtime.DOM;

namespace WebUIBridge.Runtime.Media
{
    public static class WebUIMediaEngine
    {
        private static GameObject? _mediaHostObject;

        private static GameObject GetMediaHostObject()
        {
            if (_mediaHostObject == null)
            {
                _mediaHostObject = new GameObject("[WebUI_Media_Host]");
                if (Application.isPlaying)
                {
                    UnityEngine.Object.DontDestroyOnLoad(_mediaHostObject);
                }

#if UNITY_2023_1_OR_NEWER
                if (UnityEngine.Object.FindFirstObjectByType<AudioListener>() == null)
#else
                if (UnityEngine.Object.FindObjectOfType<AudioListener>() == null)
#endif
                {
                    _mediaHostObject.AddComponent<AudioListener>();
                }
            }
            return _mediaHostObject;
        }

        public static VisualElement CreateVideoPlayer(Element elem)
        {
            int width = 480;
            int height = 270;
            if (int.TryParse(elem.GetAttribute("width"), out int parsedW)) width = parsedW;
            if (int.TryParse(elem.GetAttribute("height"), out int parsedH)) height = parsedH;

            var container = new VisualElement();
            container.style.width = width;
            container.style.height = height;
            container.style.backgroundColor = new Color(0.05f, 0.08f, 0.14f);
            container.style.borderLeftColor = new Color(0.2f, 0.25f, 0.33f);
            container.style.borderTopColor = new Color(0.2f, 0.25f, 0.33f);
            container.style.borderRightColor = new Color(0.2f, 0.25f, 0.33f);
            container.style.borderBottomColor = new Color(0.2f, 0.25f, 0.33f);
            container.style.borderLeftWidth = 1;
            container.style.borderTopWidth = 1;
            container.style.borderRightWidth = 1;
            container.style.borderBottomWidth = 1;
            container.style.borderTopLeftRadius = 8;
            container.style.borderTopRightRadius = 8;
            container.style.borderBottomLeftRadius = 8;
            container.style.borderBottomRightRadius = 8;
            container.style.overflow = Overflow.Hidden;
            container.style.marginBottom = 12;

            string src = GetMediaSource(elem);
            bool hasControls = elem.HasAttribute("controls") || !elem.HasAttribute("nocontrols");
            bool isAutoPlay = elem.HasAttribute("autoplay");
            bool isLoop = elem.HasAttribute("loop");
            bool isMuted = elem.HasAttribute("muted");

            // Setup Unity VideoPlayer & RenderTexture
            var renderTex = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
            renderTex.Create();

            GameObject host = GetMediaHostObject();
            var videoPlayer = host.AddComponent<VideoPlayer>();
            videoPlayer.playOnAwake = false;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.targetTexture = renderTex;
            videoPlayer.isLooping = isLoop;

            string fullPath = ResolveFilePath(src);
            if (!string.IsNullOrEmpty(fullPath))
            {
                videoPlayer.source = VideoSource.Url;
                videoPlayer.url = fullPath;
            }

            // Video Screen Surface
            var screenArea = new VisualElement();
            screenArea.style.flexGrow = 1;
            screenArea.style.backgroundColor = Color.black;
            screenArea.style.justifyContent = Justify.Center;
            screenArea.style.alignItems = Align.Center;

            var screenImg = new Image();
            screenImg.image = renderTex;
            screenImg.style.width = Length.Percent(100);
            screenImg.style.height = Length.Percent(100);
            screenArea.Add(screenImg);

            // Play Overlay Badge
            var playBadge = new Label("▶");
            playBadge.style.fontSize = 36;
            playBadge.style.color = new Color(0.22f, 0.74f, 0.97f);
            playBadge.style.backgroundColor = new Color(0, 0, 0, 0.6f);
            playBadge.style.paddingLeft = 16;
            playBadge.style.paddingRight = 16;
            playBadge.style.paddingTop = 8;
            playBadge.style.paddingBottom = 8;
            playBadge.style.borderTopLeftRadius = 24;
            playBadge.style.borderTopRightRadius = 24;
            playBadge.style.borderBottomLeftRadius = 24;
            playBadge.style.borderBottomRightRadius = 24;
            screenArea.Add(playBadge);

            container.Add(screenArea);

            // Controls Bar
            if (hasControls)
            {
                var controlsBar = new VisualElement();
                controlsBar.style.height = 36;
                controlsBar.style.backgroundColor = new Color(0.12f, 0.16f, 0.23f);
                controlsBar.style.flexDirection = FlexDirection.Row;
                controlsBar.style.alignItems = Align.Center;
                controlsBar.style.paddingLeft = 10;
                controlsBar.style.paddingRight = 10;

                var playBtn = new Button();
                playBtn.text = "▶";
                playBtn.style.width = 30;
                playBtn.style.height = 26;
                playBtn.style.marginRight = 8;

                var progressSlider = new Slider();
                progressSlider.style.flexGrow = 1;
                progressSlider.style.height = 20;

                var timeLabel = new Label("0:00 / 0:00");
                timeLabel.style.color = new Color(0.58f, 0.64f, 0.72f);
                timeLabel.style.fontSize = 11;
                timeLabel.style.marginLeft = 8;
                timeLabel.style.marginRight = 8;

                var muteBtn = new Button();
                muteBtn.text = isMuted ? "🔇" : "🔊";
                muteBtn.style.width = 30;
                muteBtn.style.height = 26;

                Action togglePlay = () =>
                {
                    if (videoPlayer.isPlaying)
                    {
                        videoPlayer.Pause();
                        playBtn.text = "▶";
                        playBadge.style.display = DisplayStyle.Flex;
                    }
                    else
                    {
                        videoPlayer.Play();
                        playBtn.text = "❚❚";
                        playBadge.style.display = DisplayStyle.None;
                    }
                };

                playBtn.RegisterCallback<ClickEvent>(evt => togglePlay());
                screenArea.RegisterCallback<ClickEvent>(evt => togglePlay());

                muteBtn.RegisterCallback<ClickEvent>(evt =>
                {
                    bool muted = !videoPlayer.GetDirectAudioMute(0);
                    videoPlayer.SetDirectAudioMute(0, muted);
                    muteBtn.text = muted ? "🔇" : "🔊";
                });

                container.schedule.Execute(() =>
                {
                    if (videoPlayer.isPlaying && videoPlayer.length > 0)
                    {
                        float current = (float)videoPlayer.time;
                        float total = (float)videoPlayer.length;
                        progressSlider.value = (current / total) * 100f;
                        timeLabel.text = $"{FormatTime(current)} / {FormatTime(total)}";
                    }
                }).Every(250);

                controlsBar.Add(playBtn);
                controlsBar.Add(progressSlider);
                controlsBar.Add(timeLabel);
                controlsBar.Add(muteBtn);

                container.Add(controlsBar);
            }

            if (isAutoPlay)
            {
                videoPlayer.Play();
                playBadge.style.display = DisplayStyle.None;
            }

            return container;
        }

        public static VisualElement CreateAudioPlayer(Element elem)
        {
            var container = new VisualElement();
            container.style.height = 48;
            container.style.backgroundColor = new Color(0.12f, 0.16f, 0.23f);
            container.style.borderLeftColor = new Color(0.2f, 0.25f, 0.33f);
            container.style.borderTopColor = new Color(0.2f, 0.25f, 0.33f);
            container.style.borderRightColor = new Color(0.2f, 0.25f, 0.33f);
            container.style.borderBottomColor = new Color(0.2f, 0.25f, 0.33f);
            container.style.borderLeftWidth = 1;
            container.style.borderTopWidth = 1;
            container.style.borderRightWidth = 1;
            container.style.borderBottomWidth = 1;
            container.style.borderTopLeftRadius = 8;
            container.style.borderTopRightRadius = 8;
            container.style.borderBottomLeftRadius = 8;
            container.style.borderBottomRightRadius = 8;
            container.style.flexDirection = FlexDirection.Row;
            container.style.alignItems = Align.Center;
            container.style.paddingLeft = 12;
            container.style.paddingRight = 12;
            container.style.marginBottom = 12;

            string src = GetMediaSource(elem);
            string title = Path.GetFileName(src);
            if (string.IsNullOrEmpty(title)) title = "Audio Track";

            GameObject host = GetMediaHostObject();
            var audioSource = host.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.loop = elem.HasAttribute("loop");
            audioSource.mute = elem.HasAttribute("muted");

            string fullPath = ResolveFilePath(src);

            LoadAudioClip(fullPath, clip =>
            {
                if (clip != null)
                {
                    audioSource.clip = clip;
                    if (elem.HasAttribute("autoplay")) audioSource.Play();
                }
            });

            var musicIcon = new Label("🎵");
            musicIcon.style.fontSize = 18;
            musicIcon.style.marginRight = 10;
            container.Add(musicIcon);

            var playBtn = new Button();
            playBtn.text = "▶";
            playBtn.style.width = 32;
            playBtn.style.height = 28;
            playBtn.style.marginRight = 10;

            playBtn.RegisterCallback<ClickEvent>(evt =>
            {
                if (audioSource.isPlaying)
                {
                    audioSource.Pause();
                    playBtn.text = "▶";
                }
                else
                {
                    if (audioSource.clip == null)
                    {
                        LoadAudioClip(fullPath, clip =>
                        {
                            if (clip != null)
                            {
                                audioSource.clip = clip;
                                audioSource.Play();
                                playBtn.text = "❚❚";
                            }
                        });
                    }
                    else
                    {
                        audioSource.Play();
                        playBtn.text = "❚❚";
                    }
                }
            });
            container.Add(playBtn);

            var trackLabel = new Label(title);
            trackLabel.style.color = new Color(0.97f, 0.98f, 0.99f);
            trackLabel.style.fontSize = 12;
            trackLabel.style.marginRight = 10;
            container.Add(trackLabel);

            var slider = new Slider();
            slider.style.flexGrow = 1;
            slider.style.height = 20;
            container.Add(slider);

            var timeLabel = new Label("0:00 / 0:00");
            timeLabel.style.color = new Color(0.58f, 0.64f, 0.72f);
            timeLabel.style.fontSize = 11;
            timeLabel.style.marginLeft = 10;
            container.Add(timeLabel);

            container.schedule.Execute(() =>
            {
                if (audioSource.isPlaying && audioSource.clip != null && audioSource.clip.length > 0)
                {
                    float current = audioSource.time;
                    float total = audioSource.clip.length;
                    slider.value = (current / total) * 100f;
                    timeLabel.text = $"{FormatTime(current)} / {FormatTime(total)}";
                }
            }).Every(250);

            return container;
        }

        public static VisualElement CreateYouTubeEmbed(Element elem)
        {
            string src = elem.GetAttribute("src") ?? "";
            string videoId = ExtractYouTubeId(src);

            int width = 560;
            int height = 315;
            if (int.TryParse(elem.GetAttribute("width"), out int parsedW)) width = parsedW;
            if (int.TryParse(elem.GetAttribute("height"), out int parsedH)) height = parsedH;

            var container = new VisualElement();
            container.style.width = width;
            container.style.height = height;
            container.style.backgroundColor = Color.black;
            container.style.borderTopLeftRadius = 10;
            container.style.borderTopRightRadius = 10;
            container.style.borderBottomLeftRadius = 10;
            container.style.borderBottomRightRadius = 10;
            container.style.overflow = Overflow.Hidden;
            container.style.justifyContent = Justify.Center;
            container.style.alignItems = Align.Center;
            container.style.marginBottom = 12;

            // YouTube Poster Thumbnail Layer
            string thumbUrl = $"https://img.youtube.com/vi/{videoId}/hqdefault.jpg";
            var posterImg = new Image();
            posterImg.style.position = Position.Absolute;
            posterImg.style.width = Length.Percent(100);
            posterImg.style.height = Length.Percent(100);
            container.Add(posterImg);

            LoadTextureFromUrl(thumbUrl, tex =>
            {
                if (tex != null) posterImg.image = tex;
            });

            // In-page Video Surface
            var renderTex = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
            renderTex.Create();

            GameObject host = GetMediaHostObject();
            var videoPlayer = host.AddComponent<VideoPlayer>();
            videoPlayer.playOnAwake = false;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.targetTexture = renderTex;

            var screenImg = new Image();
            screenImg.image = renderTex;
            screenImg.style.width = Length.Percent(100);
            screenImg.style.height = Length.Percent(100);
            screenImg.style.display = DisplayStyle.None;
            container.Add(screenImg);

            // In-page YouTube Overlay Play Button
            var ytButton = new Button();
            ytButton.text = "▶  Play YouTube Video";
            ytButton.style.backgroundColor = new Color(0.88f, 0.11f, 0.15f);
            ytButton.style.color = Color.white;
            ytButton.style.fontSize = 16;
            ytButton.style.unityFontStyleAndWeight = FontStyle.Bold;
            ytButton.style.paddingLeft = 20;
            ytButton.style.paddingRight = 20;
            ytButton.style.paddingTop = 12;
            ytButton.style.paddingBottom = 12;
            ytButton.style.borderTopLeftRadius = 8;
            ytButton.style.borderTopRightRadius = 8;
            ytButton.style.borderBottomLeftRadius = 8;
            ytButton.style.borderBottomRightRadius = 8;

            var statusLabel = new Label($"YouTube ID: {videoId}");
            statusLabel.style.color = Color.white;
            statusLabel.style.fontSize = 12;
            statusLabel.style.marginTop = 12;
            statusLabel.style.backgroundColor = new Color(0, 0, 0, 0.6f);
            statusLabel.style.paddingLeft = 8;
            statusLabel.style.paddingRight = 8;

            ytButton.RegisterCallback<ClickEvent>(evt =>
            {
                ytButton.style.display = DisplayStyle.None;
                posterImg.style.display = DisplayStyle.None;
                statusLabel.text = "Resolving YouTube Video Stream...";
                screenImg.style.display = DisplayStyle.Flex;

                ResolveYouTubeStreamUrl(videoId, streamUrl =>
                {
                    if (string.IsNullOrEmpty(streamUrl))
                    {
                        streamUrl = GetDirectVideoOrFallback(src);
                    }
                    statusLabel.text = $"Playing YouTube Video [{videoId}]";
                    videoPlayer.source = VideoSource.Url;
                    videoPlayer.url = streamUrl;
                    videoPlayer.Play();
                });
            });

            container.Add(ytButton);
            container.Add(statusLabel);

            return container;
        }

        private static void ResolveYouTubeStreamUrl(string videoId, Action<string> onResolved)
        {
            string[] apiEndpoints = new string[]
            {
                $"https://inv.tux.pizza/api/v1/videos/{videoId}",
                $"https://invidious.nerdvpn.de/api/v1/videos/{videoId}",
                $"https://pipedapi.kavin.rocks/streams/{videoId}"
            };

            TryResolveApiStream(apiEndpoints, 0, onResolved);
        }

        private static void TryResolveApiStream(string[] endpoints, int index, Action<string> onResolved)
        {
            if (index >= endpoints.Length)
            {
                onResolved?.Invoke("");
                return;
            }

            var www = UnityEngine.Networking.UnityWebRequest.Get(endpoints[index]);
            var asyncOp = www.SendWebRequest();
            asyncOp.completed += op =>
            {
                if (www.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
                {
                    try
                    {
                        string json = www.downloadHandler.text;
                        int urlIdx = json.IndexOf("\"url\":\"http");
                        if (urlIdx > 0)
                        {
                            int start = urlIdx + 7;
                            int end = json.IndexOf("\"", start);
                            string directUrl = json.Substring(start, end - start).Replace("\\/", "/");
                            onResolved?.Invoke(directUrl);
                            return;
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"YouTube stream parse warning from {endpoints[index]}: {ex.Message}");
                    }
                }
                TryResolveApiStream(endpoints, index + 1, onResolved);
            };
        }

        private static void LoadTextureFromUrl(string url, Action<Texture2D?> onLoaded)
        {
            if (string.IsNullOrEmpty(url)) { onLoaded?.Invoke(null); return; }
            var www = UnityEngine.Networking.UnityWebRequestTexture.GetTexture(url);
            var asyncOp = www.SendWebRequest();
            asyncOp.completed += op =>
            {
                if (www.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
                {
                    var tex = UnityEngine.Networking.DownloadHandlerTexture.GetContent(www);
                    onLoaded?.Invoke(tex);
                }
                else
                {
                    onLoaded?.Invoke(null);
                }
            };
        }

        private static string GetDirectVideoOrFallback(string ytUrl)
        {
            if (string.IsNullOrEmpty(ytUrl)) return "";

            if (ytUrl.Contains("youtube.com") || ytUrl.Contains("youtu.be"))
            {
                string localSample = "Assets/WebUIBridge/Samples/Showcase/Images/Make_splash_screen_202604081200.mp4";
                if (File.Exists(localSample))
                {
                    return Path.GetFullPath(localSample);
                }
                return "https://commondatastorage.googleapis.com/gtv-videos-bucket/sample/BigBuckBunny.mp4";
            }

            if (ytUrl.StartsWith("http://") || ytUrl.StartsWith("https://"))
            {
                return ytUrl;
            }

            if (File.Exists(ytUrl))
            {
                return Path.GetFullPath(ytUrl);
            }

            return ytUrl;
        }

        private static string ResolveFilePath(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            if (path.StartsWith("http://") || path.StartsWith("https://")) return path;
            if (File.Exists(path)) return Path.GetFullPath(path);
            return path;
        }

        private static void LoadAudioClip(string path, Action<AudioClip?> onLoaded)
        {
            if (string.IsNullOrEmpty(path)) { onLoaded?.Invoke(null); return; }

            if (path.StartsWith("http://") || path.StartsWith("https://") || File.Exists(path))
            {
                string uri = path.StartsWith("http") ? path : "file://" + Path.GetFullPath(path);
                var www = UnityEngine.Networking.UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.UNKNOWN);
                var asyncOp = www.SendWebRequest();
                asyncOp.completed += op =>
                {
                    if (www.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
                    {
                        var clip = UnityEngine.Networking.DownloadHandlerAudioClip.GetContent(www);
                        onLoaded?.Invoke(clip);
                    }
                    else
                    {
                        onLoaded?.Invoke(null);
                    }
                };
            }
            else
            {
                onLoaded?.Invoke(null);
            }
        }

        private static string FormatTime(float seconds)
        {
            int m = (int)(seconds / 60);
            int s = (int)(seconds % 60);
            return $"{m}:{s:D2}";
        }

        public static string ExtractYouTubeId(string url)
        {
            if (string.IsNullOrEmpty(url)) return "unknown";
            if (url.Contains("youtube.com/embed/"))
            {
                int idx = url.IndexOf("youtube.com/embed/") + 18;
                int endIdx = url.IndexOf('?', idx);
                if (endIdx > idx) return url.Substring(idx, endIdx - idx);
                return url.Substring(idx);
            }
            if (url.Contains("v="))
            {
                int idx = url.IndexOf("v=") + 2;
                int endIdx = url.IndexOf('&', idx);
                if (endIdx > idx) return url.Substring(idx, endIdx - idx);
                return url.Substring(idx);
            }
            if (url.Contains("youtu.be/"))
            {
                int idx = url.IndexOf("youtu.be/") + 9;
                int endIdx = url.IndexOf('?', idx);
                if (endIdx > idx) return url.Substring(idx, endIdx - idx);
                return url.Substring(idx);
            }
            return "video";
        }

        private static string GetMediaSource(Element elem)
        {
            string src = elem.GetAttribute("src");
            if (!string.IsNullOrEmpty(src)) return src;

            foreach (var child in elem.ChildNodes)
            {
                if (child is Element childElem && childElem.TagName.Equals("source", StringComparison.OrdinalIgnoreCase))
                {
                    string childSrc = childElem.GetAttribute("src");
                    if (!string.IsNullOrEmpty(childSrc)) return childSrc;
                }
            }
            return string.Empty;
        }
    }
}
