// <copyright file="SignToolInterceptorService.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignToolInterceptor.Telemetry
{
    using System.Diagnostics;
    using System.IO;
    using System.Reflection;

    internal sealed class SignToolInterceptorService : IService
    {
        public string Name { get; } = nameof(SignToolInterceptor);

        public string FileVersion { get; }

        private KVP[] Properties { get; }

        public SignToolInterceptorService()
        {
            string? assemblyVersion = null;
            string path;
            string location = Assembly.GetExecutingAssembly().Location;

            try
            {
                if (string.IsNullOrWhiteSpace(location))
                {
                    string baseDir = AppContext.BaseDirectory;
                    path = Path.Combine(baseDir, "SignToolInterceptor.exe");
                }
                else
                {
                    path = location;
                }

                FileVersionInfo fileData = FileVersionInfo.GetVersionInfo(path);
                assemblyVersion = fileData.FileVersion;
            }
            catch (FileNotFoundException)
            {
                // if we cannot find the binary, that means we might be in a strange state
                // below can try a last ditch effort to load the version for the executing assembly
            }

            if (assemblyVersion is null)
            {
                string? version = Assembly.GetExecutingAssembly()?.GetName()?.Version?.ToString();
                assemblyVersion = version ?? "FailedToGetVersion";
            }

            FileVersion = assemblyVersion;

            Properties =
            [
                new KVP(nameof(FileVersion), FileVersion)
            ];
        }

        public IEnumerable<KVP> GetProperties() => Properties;
    }
}
