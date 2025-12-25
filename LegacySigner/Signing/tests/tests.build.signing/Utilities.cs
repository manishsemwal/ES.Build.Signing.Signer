
namespace Microsoft.Internal.Windows.Tools.Signing.Tests
{
    using Microsoft.Build.Signing;
    using Microsoft.Internal.Windows.Tools.Build.Utilities;
    using System.Runtime.Serialization;

    public static class Utilities
    {
        public static CertificateInfo DeserializeCertificateInfoXml(string path)
        {
            using (System.IO.FileStream fileStream = LongFile.OpenRead(path))
            {
                DataContractSerializer serializer = new DataContractSerializer(typeof(CertificateInfo));
                CertificateInfo certificateInfo = (CertificateInfo)serializer.ReadObject(fileStream);

                return certificateInfo;
            }
        }
    }
}