using System;
using System.Collections.Generic;
using System.IO;

namespace IMS.App
{
    public interface IFileSystem
    {
        bool Exists(string path);
        byte[] ReadAllBytes(string path);
        void WriteAllBytes(string path, byte[] data);
        void CopyOverwrite(string sourcePath, string destinationPath);
        void MoveOverwrite(string sourcePath, string destinationPath);
        void Delete(string path);
        void EnsureDirectoryForFile(string path);
    }

    public sealed class PhysicalFileSystem : IFileSystem
    {
        public bool Exists(string path)
        {
            return File.Exists(path);
        }

        public byte[] ReadAllBytes(string path)
        {
            return File.ReadAllBytes(path);
        }

        public void WriteAllBytes(string path, byte[] data)
        {
            EnsureDirectoryForFile(path);
            File.WriteAllBytes(path, data);
        }

        public void CopyOverwrite(string sourcePath, string destinationPath)
        {
            EnsureDirectoryForFile(destinationPath);
            File.Copy(sourcePath, destinationPath, true);
        }

        public void MoveOverwrite(string sourcePath, string destinationPath)
        {
            EnsureDirectoryForFile(destinationPath);
            if (File.Exists(destinationPath))
            {
                string replaceBackup = destinationPath + ".replacing";
                try
                {
                    File.Replace(sourcePath, destinationPath, replaceBackup, true);
                }
                finally
                {
                    if (File.Exists(replaceBackup))
                    {
                        try
                        {
                            File.Delete(replaceBackup);
                        }
                        catch
                        {
                        }
                    }
                }
            }
            else
            {
                File.Move(sourcePath, destinationPath);
            }
        }

        public void Delete(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        public void EnsureDirectoryForFile(string path)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }
    }

    public sealed class InMemoryFileSystem : IFileSystem
    {
        private readonly Dictionary<string, byte[]> _files = new Dictionary<string, byte[]>(StringComparer.Ordinal);

        public bool Exists(string path)
        {
            return path != null && _files.ContainsKey(path);
        }

        public byte[] ReadAllBytes(string path)
        {
            byte[] data;
            if (path == null || !_files.TryGetValue(path, out data))
            {
                throw new FileNotFoundException("File not found: " + path);
            }
            byte[] copy = new byte[data.Length];
            Buffer.BlockCopy(data, 0, copy, 0, data.Length);
            return copy;
        }

        public void WriteAllBytes(string path, byte[] data)
        {
            byte[] copy = new byte[data.Length];
            Buffer.BlockCopy(data, 0, copy, 0, data.Length);
            _files[path] = copy;
        }

        public void CopyOverwrite(string sourcePath, string destinationPath)
        {
            byte[] data = ReadAllBytes(sourcePath);
            _files[destinationPath] = data;
        }

        public void MoveOverwrite(string sourcePath, string destinationPath)
        {
            byte[] data = ReadAllBytes(sourcePath);
            _files[destinationPath] = data;
            _files.Remove(sourcePath);
        }

        public void Delete(string path)
        {
            if (path != null)
            {
                _files.Remove(path);
            }
        }

        public void EnsureDirectoryForFile(string path)
        {
        }
    }
}
