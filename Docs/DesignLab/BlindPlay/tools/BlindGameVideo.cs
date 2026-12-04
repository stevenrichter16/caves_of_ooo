#if UNITY_EDITOR
using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;
using Debug = UnityEngine.Debug;

// Verification clone only. This observer sees the same completed Game view as the player.
public sealed class BlindGameVideo : MonoBehaviour
{
    const int SpoolLimit = 24 * 1024 * 1024;
    static BlindGameVideo live;
    static string last = "No recording started.";
    readonly Stopwatch elapsed = new Stopwatch();
    string folder, python, encoder, segment;
    int fps, seconds, number, width, height;
    long firstMs, lastMs, frameCount;
    BinaryWriter writer;

    public static string StartRecording(string outputDirectory, int framesPerSecond = 15, int segmentSeconds = 30)
    {
        if (!Application.isPlaying || UnityEditor.EditorApplication.isPaused)
            throw new InvalidOperationException("Start during unpaused Play Mode with the Game view visible.");
        if (live != null) return live.Summary();
        if (framesPerSecond < 8 || framesPerSecond > 30 || segmentSeconds < 5 || segmentSeconds > 45)
            throw new ArgumentOutOfRangeException("Choose 8–30 frames/second and 5–45 seconds per segment.");
        if (!Path.IsPathRooted(outputDirectory)) throw new ArgumentException("Use an absolute output directory.");
        string script = Path.Combine(Path.GetDirectoryName(Application.dataPath), "BlindStudyTools", "encode_video.py");
        if (!File.Exists(script)) throw new FileNotFoundException("Install the recording encoder in the clone.", script);
        string executable = Environment.GetEnvironmentVariable("BLIND_VIDEO_PYTHON");
        if (string.IsNullOrEmpty(executable))
            executable = File.Exists("/opt/homebrew/bin/python3") ? "/opt/homebrew/bin/python3" :
                File.Exists("/usr/bin/python3") ? "/usr/bin/python3" : "python";
        string path = Path.Combine(outputDirectory, DateTime.UtcNow.ToString("yyyyMMddTHHmmssfffZ") + "-" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(path);
        var host = new GameObject("Blind play Game view recording");
        host.hideFlags = HideFlags.HideInHierarchy;
        DontDestroyOnLoad(host);
        live = host.AddComponent<BlindGameVideo>();
        live.folder = path;
        live.python = executable;
        live.encoder = script;
        live.fps = framesPerSecond;
        live.seconds = segmentSeconds;
        live.lastMs = -1;
        live.elapsed.Start();
        File.WriteAllText(Path.Combine(path, "session.txt"), "utc_start=" + DateTime.UtcNow.ToString("o") +
            "\ntarget_fps=" + framesPerSecond + "\nsegment_seconds=" + segmentSeconds + "\n");
        live.StartCoroutine(live.RecordFrames());
        return live.Summary();
    }

    public static string Status() => live != null ? live.Summary() : last;
    public static string StopRecording()
    {
        if (live == null) return last;
        live.Finish();
        return last;
    }

    string Summary() => folder + " | " + frameCount + " game frames | segment " + number;
    static string Quote(string s) => "\"" + s.Replace("\"", "\\\"") + "\"";

    IEnumerator RecordFrames()
    {
        var endOfFrame = new WaitForEndOfFrame();
        double due = 0;
        while (live == this)
        {
            yield return endOfFrame;
            if (live != this) yield break;
            double now = elapsed.Elapsed.TotalMilliseconds;
            if (now < due) continue;
            due += (Math.Floor((now - due) * fps / 1000.0) + 1) * 1000.0 / fps;
            Texture2D image = null;
            try
            {
                image = ScreenCapture.CaptureScreenshotAsTexture();
                if (image == null || image.width < 2 || image.height < 2) throw new IOException("The Game view returned no frame.");
                byte[] jpeg = ImageConversion.EncodeToJPG(image, 84);
                if (jpeg == null || jpeg.Length == 0 || jpeg.Length > SpoolLimit) throw new IOException("Invalid Game-view frame size.");
                long stamp = (long)now;
                if (lastMs >= 0 && stamp - lastMs > 2000)
                {
                    long cutoff = lastMs + Math.Max(1, 1000 / fps);
                    CloseSegment(cutoff);
                    File.AppendAllText(Path.Combine(folder, "gaps.tsv"), cutoff + "\t" + stamp + "\n");
                }
                if (writer != null && (stamp - firstMs >= seconds * 1000 || width != image.width || height != image.height
                    || writer.BaseStream.Position + jpeg.Length + 24 > SpoolLimit)) CloseSegment(stamp);
                if (writer == null)
                {
                    width = image.width;
                    height = image.height;
                    firstMs = stamp;
                    segment = Path.Combine(folder, "segment-" + (++number).ToString("D4"));
                    writer = new BinaryWriter(new FileStream(segment + ".open", FileMode.CreateNew, FileAccess.Write, FileShare.Read));
                    writer.Write(Encoding.ASCII.GetBytes("BGVF0001"));
                    writer.Write(width); writer.Write(height); writer.Write(fps);
                }
                writer.Write(stamp); writer.Write(jpeg.Length); writer.Write(jpeg);
                frameCount++;
                lastMs = stamp;
            }
            catch (Exception e)
            {
                File.AppendAllText(Path.Combine(folder, "capture-error.txt"), e + "\n");
                Debug.LogError("Blind Game-view recording stopped: " + e.Message);
                Finish();
            }
            finally { if (image != null) Destroy(image); }
        }
    }

    void CloseSegment(long endMs)
    {
        if (writer == null) return;
        var completing = writer;
        writer = null;
        using (completing)
        {
            completing.Write(Math.Max(lastMs + 1, endMs));
            completing.Write(0);
        }
        string ready = segment + ".frames";
        File.Move(segment + ".open", ready);
        try
        {
            using (Process.Start(new ProcessStartInfo {
                FileName = python, Arguments = Quote(encoder) + " " + Quote(ready),
                UseShellExecute = false, CreateNoWindow = true
            })) { }
        }
        catch (Exception e) { File.WriteAllText(segment + ".error.txt", e.ToString()); }
    }

    void Finish()
    {
        if (live != this) return;
        live = null;
        long stop = elapsed.ElapsedMilliseconds;
        if (lastMs >= 0 && stop - lastMs > 2000)
        {
            long cutoff = lastMs + Math.Max(1, 1000 / fps);
            File.AppendAllText(Path.Combine(folder, "gaps.tsv"), cutoff + "\t" + stop + "\n");
            stop = cutoff;
        }
        try { CloseSegment(stop); }
        finally
        {
            last = Summary() + " | stopped; verified segments have MP4 and JSON files";
            File.AppendAllText(Path.Combine(folder, "session.txt"), "utc_stop=" + DateTime.UtcNow.ToString("o") + "\nframes=" + frameCount + "\n");
            Destroy(gameObject);
        }
    }

    void OnDisable() { if (live == this) Finish(); }
}
#endif
