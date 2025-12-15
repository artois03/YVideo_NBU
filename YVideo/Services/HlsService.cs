using System.Diagnostics;
using System.Text;

namespace YVideo.Services
{
    public static class HlsService
    {
        private const string FFMPEG = @"C:\ffmpeg\bin\ffmpeg.exe";
        private const string FFPROBE = @"C:\ffmpeg\bin\ffprobe.exe";

        public static bool CanRemux(string inputFile)
        {
            return File.Exists(inputFile) && File.Exists(FFMPEG) && File.Exists(FFPROBE);
        }

        public static bool EnsureHls(int titleId, string inputFile, string outputRoot, out string error)
        {
            error = "";

            var outDir = Path.Combine(outputRoot, titleId.ToString());
            var master = Path.Combine(outDir, "master.m3u8");

            Directory.CreateDirectory(outDir);

            // ако вече е генерирано – ок
            if (File.Exists(master))
                return true;

            // чистим старите .ts/.m3u8 (важно!)
            CleanHlsFolder(outDir);

            // проверка видео кодек
            var videoCodec = GetVideoCodec(inputFile, out var vErr);
            if (!string.IsNullOrWhiteSpace(vErr))
            {
                error = "ffprobe video codec failed:\n" + vErr;
                return false;
            }

            bool safeToCopyVideo = string.Equals(videoCodec, "h264", StringComparison.OrdinalIgnoreCase);

            string multiErr = "";
            string transErr = "";

            // 1) Ако е H264 -> пробваме multi-audio (copy video + aac audio)
            if (safeToCopyVideo)
            {
                if (TryMultiAudioHls_CopyVideo_AacAudio(inputFile, outDir, out multiErr))
                    return true;
            }

            // 2) fallback: transcode (работи и за AVI / диви кодеци)
            if (TryTranscodeHls_SingleAudio(inputFile, outDir, out transErr))
                return true;

            // error message
            if (safeToCopyVideo)
                error = "Multi-audio (copy video) failed:\n" + multiErr + "\n\nFallback transcode failed:\n" + transErr;
            else
                error = $"Video codec is '{videoCodec}', so copy-video path was skipped.\n\nFallback transcode failed:\n{transErr}";

            return false;
        }

        // -------------------------
        // Multi-audio: VIDEO copy + AUDIO AAC playlists + master.m3u8
        // -------------------------
        private static bool TryMultiAudioHls_CopyVideo_AacAudio(string inputFile, string outDir, out string error)
        {
            error = "";

            var tracks = GetAudioTracks(inputFile, out var probeErr);
            if (!string.IsNullOrWhiteSpace(probeErr))
            {
                error = "ffprobe audio failed:\n" + probeErr;
                return false;
            }

            if (tracks.Count == 0)
            {
                error = "No audio tracks found.";
                return false;
            }

            var videoPlaylist = Path.Combine(outDir, "v.m3u8");

            // VIDEO ONLY (copy)
            {
                var args =
                    $"-y -hide_banner -loglevel error -fflags +genpts -i \"{inputFile}\" " +
                    "-map 0:v:0 -c:v copy -an " +
                    "-f hls -hls_time 6 -hls_list_size 0 -hls_flags independent_segments " +
                    $"-hls_segment_filename \"{outDir}\\seg_v_%03d.ts\" " +
                    $"\"{videoPlaylist}\"";

                if (!RunProcess(FFMPEG, args, out var err))
                {
                    error = "Video playlist failed.\n" + err;
                    return false;
                }
            }

            // AUDIO playlists (encode to AAC)
            for (int i = 0; i < tracks.Count; i++)
            {
                var audioPlaylist = Path.Combine(outDir, $"a_{i}.m3u8");

                var args =
                    $"-y -hide_banner -loglevel error -fflags +genpts -i \"{inputFile}\" " +
                    $"-map 0:a:{i} -vn -c:a aac -b:a 192k -ac 2 " +
                    "-f hls -hls_time 6 -hls_list_size 0 -hls_flags independent_segments " +
                    $"-hls_segment_filename \"{outDir}\\seg_a{i}_%03d.ts\" " +
                    $"\"{audioPlaylist}\"";

                if (!RunProcess(FFMPEG, args, out var err))
                {
                    error = $"Audio track {i} failed.\n{err}";
                    return false;
                }
            }

            WriteMaster(outDir, tracks);
            return File.Exists(Path.Combine(outDir, "master.m3u8"));
        }

        // -------------------------
        // Fallback: transcode HLS (single audio) – works for AVI
        // -------------------------
        private static bool TryTranscodeHls_SingleAudio(string inputFile, string outDir, out string error)
        {
            error = "";

            var master = Path.Combine(outDir, "master.m3u8");

            var args =
                $"-y -hide_banner -loglevel error -fflags +genpts -i \"{inputFile}\" " +
                "-map 0:v:0 -map 0:a:0 " +
                "-c:v libx264 -preset veryfast -crf 23 -pix_fmt yuv420p " +
                "-c:a aac -b:a 192k -ac 2 " +
                "-f hls -hls_time 6 -hls_list_size 0 -hls_flags independent_segments " +
                $"-hls_segment_filename \"{outDir}\\seg_%03d.ts\" " +
                $"\"{master}\"";

            if (!RunProcess(FFMPEG, args, out var err))
            {
                error = err;
                return false;
            }

            return File.Exists(master);
        }

        // =========================
        // helpers
        // =========================
        private static void CleanHlsFolder(string outDir)
        {
            try
            {
                foreach (var f in Directory.GetFiles(outDir, "*.m3u8"))
                    File.Delete(f);
                foreach (var f in Directory.GetFiles(outDir, "*.ts"))
                    File.Delete(f);
            }
            catch
            {
                // ignore
            }
        }

        private static bool RunProcess(string exe, string args, out string error)
        {
            error = "";

            var p = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = exe,
                    Arguments = args,
                    RedirectStandardError = true,
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            p.Start();
            var stderr = p.StandardError.ReadToEnd();
            var stdout = p.StandardOutput.ReadToEnd();
            p.WaitForExit();

            if (p.ExitCode != 0)
            {
                error = $"exit {p.ExitCode}\nSTDERR:\n{stderr}\nSTDOUT:\n{stdout}";
                return false;
            }

            return true;
        }

        private static string GetVideoCodec(string file, out string error)
        {
            error = "";

            var p = Process.Start(new ProcessStartInfo
            {
                FileName = FFPROBE,
                Arguments = "-v error -select_streams v:0 -show_entries stream=codec_name -of default=nw=1:nk=1 \"" + file + "\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });

            var output = p!.StandardOutput.ReadToEnd();
            var err = p.StandardError.ReadToEnd();
            p.WaitForExit();

            if (p.ExitCode != 0)
            {
                error = err;
                return "";
            }

            return output.Trim();
        }

        private static List<AudioTrack> GetAudioTracks(string file, out string error)
        {
            error = "";
            var tracks = new List<AudioTrack>();

            var p = Process.Start(new ProcessStartInfo
            {
                FileName = FFPROBE,
                Arguments =
                    "-v error -select_streams a " +
                    "-show_entries stream=index:stream_tags=language,title " +
                    "-of csv=p=0 \"" + file + "\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });

            var output = p!.StandardOutput.ReadToEnd();
            var err = p.StandardError.ReadToEnd();
            p.WaitForExit();

            if (p.ExitCode != 0)
            {
                error = err;
                return tracks;
            }

            foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = line.Trim().Split(',', StringSplitOptions.None);

                var lang = parts.Length > 1 && !string.IsNullOrWhiteSpace(parts[1]) ? parts[1].Trim() : "und";
                var title = parts.Length > 2 && !string.IsNullOrWhiteSpace(parts[2]) ? parts[2].Trim() : null;

                tracks.Add(new AudioTrack { Language = lang, Title = title });
            }

            return tracks;
        }

        private static void WriteMaster(string outDir, List<AudioTrack> tracks)
        {
            var sb = new StringBuilder();
            sb.AppendLine("#EXTM3U");
            sb.AppendLine("#EXT-X-VERSION:3");

            for (int i = 0; i < tracks.Count; i++)
            {
                var label = FriendlyAudioLabel(tracks[i], i);

                sb.AppendLine(
                    $"#EXT-X-MEDIA:TYPE=AUDIO,GROUP-ID=\"audio\",NAME=\"{Escape(label)}\"," +
                    $"DEFAULT={(i == 0 ? "YES" : "NO")},AUTOSELECT=YES,URI=\"a_{i}.m3u8\""
                );
            }

            sb.AppendLine("#EXT-X-STREAM-INF:BANDWIDTH=800000,AUDIO=\"audio\"");
            sb.AppendLine("v.m3u8");

            File.WriteAllText(Path.Combine(outDir, "master.m3u8"), sb.ToString());
        }

        private static string FriendlyAudioLabel(AudioTrack t, int i)
        {
            var title = (t.Title ?? "").Trim();
            var lang = (t.Language ?? "und").Trim().ToLowerInvariant();

            string langName = lang switch
            {
                "eng" => "English",
                "en" => "English",
                "bul" => "Bulgarian",
                "bg" => "Bulgarian",
                _ => lang.ToUpperInvariant()
            };

            if (!string.IsNullOrWhiteSpace(title))
                return $"{langName} - {title}";

            return $"{langName} - Track {i}";
        }

        private static string Escape(string s) =>
            s.Replace("\"", "").Replace("\r", "").Replace("\n", "").Trim();

        private class AudioTrack
        {
            public string? Language { get; set; }
            public string? Title { get; set; }
        }
    }
}
