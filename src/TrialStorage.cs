// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 MonitorCrop contributors
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace MonitorCrop
{
    internal enum TrialIntent { Test = 1, Apply = 2, Reset = 3 }

    internal sealed class TrialRequest
    {
        private const int Version = 1;
        internal readonly TrialIntent Intent;
        internal readonly int Selected, OwnerId;
        internal readonly long OwnerStarted;
        internal readonly DisplaySnapshot Original, Candidate;

        internal TrialRequest(TrialIntent intent, int selected, DisplaySnapshot original, DisplaySnapshot candidate)
            : this(intent, selected, original, candidate, Process.GetCurrentProcess()) { }

        private TrialRequest(TrialIntent intent, int selected, DisplaySnapshot original, DisplaySnapshot candidate, Process owner)
            : this(intent, selected, original, candidate, owner.Id, owner.StartTime.ToUniversalTime().Ticks)
        {
            owner.Dispose();
        }

        private TrialRequest(TrialIntent intent, int selected, DisplaySnapshot original, DisplaySnapshot candidate, int ownerId, long ownerStarted)
        {
            if (!Enum.IsDefined(typeof(TrialIntent), intent) || selected < 0 || selected >= original.DevicePaths.Length || !original.SamePaths(candidate))
                throw new InvalidDataException(Ui.T("Invalid trial topology.", "Nieprawidłowa topologia w żądaniu próby."));
            for (int i = 0; i < original.DevicePaths.Length; i++)
                if (i != selected && !original.SameModes(i, candidate, i))
                    throw new InvalidDataException(Ui.T("The request would modify another display.", "Żądanie próby zawiera zmianę innego monitora."));
            Intent = intent;
            Selected = selected;
            OwnerId = ownerId;
            OwnerStarted = ownerStarted;
            Original = original;
            Candidate = candidate;
        }

        internal string DevicePath { get { return Original.DevicePaths[Selected]; } }

        internal void Write(BinaryWriter writer)
        {
            writer.Write(Version);
            writer.Write((int)Intent);
            writer.Write(Selected);
            writer.Write(OwnerId);
            writer.Write(OwnerStarted);
            Original.Write(writer);
            Candidate.Write(writer);
        }

        internal static TrialRequest Read(BinaryReader reader)
        {
            if (reader.ReadInt32() != Version) throw new InvalidDataException(Ui.T("Unknown trial version.", "Nieznana wersja zapisu próby."));
            var intent = (TrialIntent)reader.ReadInt32();
            int selected = reader.ReadInt32();
            int ownerId = reader.ReadInt32();
            long ownerStarted = reader.ReadInt64();
            DisplaySnapshot original = DisplaySnapshot.Read(reader);
            DisplaySnapshot candidate = DisplaySnapshot.Read(reader);
            return new TrialRequest(intent, selected, original, candidate, ownerId, ownerStarted);
        }

        internal bool OwnerIsRunning()
        {
            try
            {
                using (Process owner = Process.GetProcessById(OwnerId))
                    return !owner.HasExited && owner.StartTime.ToUniversalTime().Ticks == OwnerStarted;
            }
            catch (ArgumentException) { return false; }
            catch (InvalidOperationException) { return false; }
            catch (System.ComponentModel.Win32Exception) { return false; }
        }
    }

    internal sealed class TrialStore
    {
        internal readonly string Root;
        private readonly string session;

        internal TrialStore(string root)
        {
            Root = root;
            using (Process process = Process.GetCurrentProcess())
                session = Path.Combine(root, "Trials", process.SessionId.ToString(CultureInfo.InvariantCulture));
        }

        internal static TrialStore ForUser()
        {
            return new TrialStore(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MonitorCrop"));
        }

        internal TrialFiles Create(TrialRequest request)
        {
            TrialFiles files = ForId(Guid.NewGuid());
            Directory.CreateDirectory(files.DirectoryPath);
            DurableFile.Write(files.RequestPath, request.Write);
            return files;
        }

        internal TrialFiles ForId(Guid id) { return new TrialFiles(id, Path.Combine(session, id.ToString("N"))); }

        internal IEnumerable<TrialFiles> Pending(Guid except)
        {
            if (!Directory.Exists(session)) yield break;
            foreach (string directory in Directory.EnumerateDirectories(session).OrderBy(Directory.GetCreationTimeUtc))
            {
                Guid id;
                if (!Guid.TryParseExact(Path.GetFileName(directory), "N", out id) || id == except) continue;
                TrialFiles files = ForId(id);
                if (files.Armed && !files.Finished) yield return files;
            }
        }

        internal bool HasBaseline(string devicePath) { return !string.IsNullOrEmpty(devicePath) && File.Exists(BaselinePath(devicePath)); }

        internal DisplaySnapshot LoadBaseline(string devicePath)
        {
            return DurableFile.Read(BaselinePath(devicePath), reader =>
            {
                if (reader.ReadInt32() != 1) throw new InvalidDataException(Ui.T("Unknown backup version.", "Nieznana wersja kopii konfiguracji."));
                DisplaySnapshot baseline = DisplaySnapshot.Read(reader);
                if (baseline.IndexOf(devicePath) < 0) throw new InvalidDataException(Ui.T("Backup belongs to a different display.", "Kopia nie dotyczy wybranego monitora."));
                return baseline;
            });
        }

        internal void SaveBaseline(TrialRequest request)
        {
            string path = BaselinePath(request.DevicePath);
            if (!File.Exists(path)) DurableFile.Write(path, writer => { writer.Write(1); request.Original.Write(writer); });
        }

        internal void RemoveBaseline(string devicePath) { File.Delete(BaselinePath(devicePath)); }

        private string BaselinePath(string devicePath)
        {
            using (var sha = SHA256.Create())
            {
                byte[] key = sha.ComputeHash(Encoding.UTF8.GetBytes(devicePath.ToUpperInvariant()));
                return Path.Combine(Root, "Originals", BitConverter.ToString(key).Replace("-", "") + ".bin");
            }
        }
    }

    internal sealed class TrialFiles
    {
        internal readonly Guid Id;
        internal readonly string DirectoryPath;

        internal TrialFiles(Guid id, string directory) { Id = id; DirectoryPath = directory; }

        internal string RequestPath { get { return At("request.bin"); } }
        internal string LogPath { get { return At("trial.log"); } }
        internal bool Armed { get { return File.Exists(At("armed")); } }
        internal bool Finished { get { return File.Exists(At("result.bin")); } }
        internal bool KeepRequested { get { return File.Exists(At("keep")); } }
        internal bool CancelRequested { get { return File.Exists(At("cancel")); } }
        internal bool Saving { get { return File.Exists(At("saving")); } }

        internal void Arm() { Mark("armed"); }
        internal void MarkSaving() { Mark("saving"); }
        internal void Keep()
        {
            if (Armed && !Finished && !CancelRequested && Deadline() > Stopwatch.GetTimestamp()) Mark("keep");
        }
        internal void Cancel() { Mark("cancel"); }
        internal void Finish(string message) { DurableFile.Write(At("result.bin"), writer => writer.Write(message)); }
        internal string Result() { return Finished ? DurableFile.Read(At("result.bin"), reader => reader.ReadString()) : null; }
        internal void Ready(long deadline) { DurableFile.Write(At("deadline.bin"), writer => writer.Write(deadline)); }
        internal long Deadline() { return File.Exists(At("deadline.bin")) ? DurableFile.Read(At("deadline.bin"), reader => reader.ReadInt64()) : 0; }
        internal TrialRequest Load() { return DurableFile.Read(RequestPath, TrialRequest.Read); }

        internal void Log(string message)
        {
            try
            {
                File.AppendAllText(LogPath, DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture) + "  " + Ui.Redact(message) + Environment.NewLine,
                    new UTF8Encoding(false));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private string At(string name) { return Path.Combine(DirectoryPath, name); }
        private void Mark(string name)
        {
            string path = At(name);
            if (!File.Exists(path)) DurableFile.Write(path, writer => writer.Write((byte)1));
        }
    }

    internal static class DurableFile
    {
        internal static void Write(string path, Action<BinaryWriter> write, bool replace = false)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            // Keep the staging name short even for long, hashed backup names.
            string temporary = Path.Combine(Path.GetDirectoryName(path), Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var writer = new BinaryWriter(stream, Encoding.UTF8))
                {
                    write(writer);
                    writer.Flush();
                    stream.Flush(true);
                }
                if (replace && File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }

        internal static T Read<T>(string path, Func<BinaryReader, T> read)
        {
            using (var reader = new BinaryReader(File.OpenRead(path), Encoding.UTF8))
            {
                if (reader.BaseStream.Length > 256 * 1024) throw new InvalidDataException(Ui.T("Backup exceeds the size limit.", "Kopia konfiguracji przekracza dozwolony rozmiar."));
                T result = read(reader);
                if (reader.BaseStream.Position != reader.BaseStream.Length) throw new InvalidDataException(Ui.T("Unexpected data in configuration file.", "Nadmiarowe dane w zapisie konfiguracji."));
                return result;
            }
        }
    }
}
