using System;
using System.IO;
using System.Text;
using Verse;

namespace NotifyCrisis.Core
{
    // Log tag [NotifyCrisis]. Event() always writes: it is for the events the
    // mod creates (an alert starting or ending, a popup, a click, a vehicle
    // timer reaching five minutes) and each is written once per event, never
    // per frame or per recalculation. Detail() is the optional intermediate
    // layer and only writes when the verbose setting is on.
    public static class CrisisLog
    {
        public static bool VerboseLogging = true;

        private const string Prefix = "[NotifyCrisis] ";

        public static void Event(string text)
        {
            Log.Message(Prefix + text);
        }

        public static void Detail(string text)
        {
            if (VerboseLogging)
            {
                Log.Message(Prefix + text);
            }
        }

        // ALERT lines go to NotifyCrisis.log only, never Player.log (order 161.1b, 2026-12-06), so they cannot spend
        // RimWorld's message cap. Same pattern as BotBuddies.log: previous session kept as NotifyCrisis-prev.log,
        // flushed per line, never throws; if the file cannot open the line is dropped.
        private static readonly object fileLock = new object();
        private static StreamWriter writer;
        private static bool tried;

        public static void FileEvent(string text)
        {
            lock (fileLock)
            {
                try
                {
                    if (!tried)
                    {
                        tried = true;
                        string folder = GenFilePaths.SaveDataFolderPath;
                        string path = Path.Combine(folder, "NotifyCrisis.log");
                        string prev = Path.Combine(folder, "NotifyCrisis-prev.log");
                        try
                        {
                            if (File.Exists(path))
                            {
                                if (File.Exists(prev))
                                {
                                    File.Delete(prev);
                                }
                                File.Move(path, prev);
                            }
                        }
                        catch (Exception e)
                        {
                            Log.Warning(Prefix + "could not keep NotifyCrisis-prev.log, overwriting NotifyCrisis.log: " + e.Message);
                        }
                        // ReadWrite|Delete sharing so the log watcher's short opens never collide with this held handle.
                        FileStream stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
                        writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
                        writer.WriteLine("=== Notify Crisis In Progress - " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " ===");
                    }
                    if (writer != null)
                    {
                        writer.WriteLine(DateTime.Now.ToString("HH:mm:ss") + "  " + text);
                    }
                }
                catch (Exception e)
                {
                    try
                    {
                        if (writer != null)
                        {
                            writer.Dispose();
                        }
                    }
                    catch (Exception)
                    {
                    }
                    writer = null;
                    Log.Warning(Prefix + "could not write NotifyCrisis.log, file lines are dropped: " + e.Message);
                }
            }
        }

        public static void FileDetail(string text)
        {
            if (VerboseLogging)
            {
                FileEvent(text);
            }
        }

        public static void Warn(string text)
        {
            Log.Warning(Prefix + text);
        }
    }
}
