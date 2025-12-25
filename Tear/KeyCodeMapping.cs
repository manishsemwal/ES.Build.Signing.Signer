// <copyright file="KeyCodeMapping.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

using System.Reflection;
using System.Text;
using ES.Build.Signing.Data;
using ES.Build.Signing.Data.DataModels;

/// <summary>
/// A class that builds all the relationships between the config files in signing and prodices a csv file
/// </summary>
public class KeyCodeMapping
{
    internal class SigningOptionDetails
    {
        public string Algorithm { get; internal set; }
        public string Architecture { get; internal set; }
        public string EkuType { get; internal set; }
        public string EKUs { get; internal set; }
        public string Hash { get; internal set; }
        public List<CopsMapping> Mapping { get; internal set; }
        public string Name { get; internal set; }
        public string SubjectName { get; internal set; }
    }

    internal class CopsMapping
    {
        public SigningOptionDetails Parent { get; internal set; }
        public string SigningLevel { get; internal set; }
        public string CopsId { get; internal set; }
        public List<string> EsrpKeyCodes { get; internal set; }

        public CopsMapping(SigningOptionDetails parent) { Parent = parent; }
    }

    /// <summary>
    /// Builds all relationships and dumps it to out.csv in the exe dir.
    /// </summary>
    public void BuildMapping()
    {
        List<SigningOptionDetails> options = [];

        ScenarioProvider scenarioProvider = new("ES.Build.Signing.Data.Scenarios.Scenarios.xml");
        foreach (Scenario scenario in scenarioProvider.GetScenarios())
        {
            ArchitectureType arch = ArchitectureType.any;
            foreach(string certificateInfoName in scenario.CertificateInfos)
            {
                options.Add(GatherAllData(scenario, arch, certificateInfoName));
            }

            foreach (ArchitectureCertificateInfo archCertificateInfoDetails in scenario.ArchitectureCertificateInfos)
            {
                arch = archCertificateInfoDetails.ArchitectureType;
                foreach(string certificateInfoName in archCertificateInfoDetails.CertificateInfos)
                {
                    options.Add(GatherAllData(scenario, arch, certificateInfoName));
                }
            }
        }

        // flatten
        var flat = options
            .SelectMany(o => o.Mapping)
            .Select(o => new
            {
                o.Parent.Name,
                o.Parent.SubjectName,
                o.Parent.EKUs,
                o.Parent.EkuType,
                o.Parent.Hash,
                o.Parent.Algorithm,
                o.SigningLevel,
                o.CopsId,
                KeyCodes = o.EsrpKeyCodes.Distinct().Aggregate((a, b) => a + ";" + b)
            });

        // write out csv
        WriteToCSV(flat, "out.csv");
    }

    internal void WriteToCSV<T>(IEnumerable<T> collection, string path)
    {
        const int bufferSize = 8192;

        using StreamWriter writer = new(path, false, Encoding.UTF8, bufferSize);
        PropertyInfo[] properties = typeof(T).GetProperties();
        writer.WriteLine(string.Join(",", properties.Select(p => p.Name)));  // Modified line

        Memory<char> buffer = new(new char[bufferSize]);
        StringBuilder builder = new(bufferSize);

        foreach (T item in collection)
        {
            builder.Clear();

            foreach (PropertyInfo property in properties)
            {
                if (builder.Length > 0)
                {
                    builder.Append(',');
                }

                object value = property.GetValue(item);
                string valueStr = value?.ToString() ?? string.Empty;
                builder.Append(valueStr);
            }

            int length = Math.Min(builder.Length, buffer.Length);
            builder.ToString().AsSpan()[..length].CopyTo(buffer.Span);

            writer.WriteLine(buffer[..length].ToString());
        }
    }

    internal SigningOptionDetails GatherAllData(Scenario scenario, ArchitectureType architecture, string certificateInfoName)
    {
        SigningOptionDetails option = new()
        {
            Name = scenario.Name!,
            Architecture = architecture.ToString().ToLower()
        };

        CertificateInfo certificateInfo = LoadCertInfoDetails(certificateInfoName);
        option.SubjectName = certificateInfo.Subject.ToString();
        option.EKUs = certificateInfo.Ekus.Select(x => x.Value).Aggregate((a, b) => a + ";" + b)!;
        option.EkuType = scenario.EkuType!;
        option.Algorithm = scenario.Algorithm?.ToString().ToLower()!;
        option.Hash = scenario.Hash?.ToString().ToLower()!;

        // find cops data
        option.Mapping = [];
        foreach(string signingLevel in new[] { "Test", "Flight", "Preproduction", "Production" })
        {
            SigningPolicy signingPolicy = LoadPolicyInfo(signingLevel);

            foreach (SigningPolicyScenario policy in signingPolicy.SigningScenarioCollection)
            {
                if (policy.Eku == option.EkuType.ToLower() && policy.Alg == option.Algorithm && policy.HashType == option.Hash && policy.Arch == option.Architecture)
                {
                    CopsMapping mapping = new(option)
                    {
                        SigningLevel = signingLevel,
                        CopsId = signingLevel switch
                        {
                            "Test" => policy.PRSID.Test,
                            "Flight" => policy.PRSID.Flight,
                            "Preproduction" => policy.PRSID.Preproduction,
                            "Production" => policy.PRSID.Production,
                            _ => "NotMapped"
                        }
                    };

                    try
                    {
                        CopsData[] copsDatas = LoadCopsFile(mapping.CopsId);
                        if (copsDatas is null)
                        {
                            mapping.EsrpKeyCodes =
                            [
                                "ESRP Signing Disabbled"
                            ];
                        }
                        else if (copsDatas.Length is 0)
                        {
                            mapping.EsrpKeyCodes =
                            [
                                "No ESRP Mappings Found"
                            ];
                        }
                        else
                        {
                            mapping.EsrpKeyCodes = new(copsDatas.Length);
                            foreach (CopsData copsData in copsDatas)
                            {
                                mapping.EsrpKeyCodes.Add(copsData.KeyCode);
                            }
                        }
                    }
                    catch (FileNotFoundException)
                    {
                        mapping.EsrpKeyCodes =
                        [
                            $"COPS Id was {mapping.CopsId} but no file was found."
                        ];
                    }

                    option.Mapping.Add(mapping);
                }
            }
        }

        return option;
    }

    internal CertificateInfo LoadCertInfoDetails(string certificateInfoName)
    {
        EkuValueProvider ekuValueProvider = new("ES.Build.Signing.Data.Scenarios.EkuValues.xml");
        CertificateInfoProvider certificateInfoProvider = new(ekuValueProvider, "ES.Build.Signing.Data.Scenarios.CertificateInfo");

        return certificateInfoProvider.GetCertificateInfo(certificateInfoName);
    }

    internal SigningPolicy LoadPolicyInfo(string signingLevel)
    {
        string policyFile = signingLevel != "Flight" ?
            "ES.Build.Signing.Data.Policy.windows_signing_policy.xml" :
            "ES.Build.Signing.Data.Policy.esrpclient_digest_policy.xml";
        SigningPolicy signingPolicy = SigningPolicy.Deserialize(policyFile);

        return signingPolicy;
    }

    internal CopsData[] LoadCopsFile(string copsId)
    {
        if (int.TryParse(copsId, out int id) && id is 0) { return null; }

        CopsData[] copsData = Cops.Deserialize(ResourceHelper.ReadAllText($"ES.Build.Signing.Data.ESRPConfig.cops.{copsId}.json"));
        return copsData;
    }
}
