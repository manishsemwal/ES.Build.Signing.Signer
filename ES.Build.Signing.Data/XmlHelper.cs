// <copyright file="XmlHelper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data;

using System.Linq;
using System.Xml;
using System.Xml.Linq;
using ES.Build.Signing.Data.DataModels;

public static class XmlHelper
{
    /// <summary>
    /// Deserialize the xml
    /// </summary>
    /// <param name="xml">The xml content</param>
    /// <param name="legacyFormat">Optional: Determines if extra formatting is needed for legacy files which will slow down parsing; defaults to true</param>
    /// <returns>The deserialize object; otherwise [default(T)] if the xml could not be parsed</returns>
    public static T? Deserialize<T>(string xml, bool legacyFormat = true)
    {
        ArgumentNullException.ThrowIfNull(xml);

        string formattedXml = xml;
        if (legacyFormat)
        {
            // Remove namespaces from xml as it adds complexity that is not needed
            XElement xmlWithoutNamespaces = RemoveAllNamespaces(XElement.Parse(xml));
            formattedXml = xmlWithoutNamespaces.ToString();

            // Remove legacy formatting of specific objects
            formattedXml = typeof(T).Name switch
            {
                nameof(ArrayOfScenario) => FormatCertificateInfo(XElement.Parse(formattedXml)).ToString(),
                nameof(ArrayOfScenarioFilter) => FormatScenarioFilter(XElement.Parse(formattedXml)).ToString(),
                _ => formattedXml
            };
        }

        XmlSerializer serializer = new(typeof(T));
        using TextReader reader = new StringReader(formattedXml);
        {
            var t = serializer.Deserialize(reader);
            if (t is not null)
            {
                return (T)t;
            }
        }

        return default;
    }

    /// <summary>
    /// Serialize the XML to string
    /// </summary>
    /// <typeparam name="T">The type to serialize</typeparam>
    /// <param name="xml">The xml contents</param>
    /// <returns>The serialized string</returns>
    public static string Serialize<T>(T objectToSerialize)
    {
        ArgumentNullException.ThrowIfNull(objectToSerialize);

        using StringWriter stringWriterStream = new();
        using XmlWriter xmlWriter = XmlWriter.Create(stringWriterStream, new XmlWriterSettings { OmitXmlDeclaration = true, Indent = true });

        XmlSerializer serializer = new(typeof(T));
        serializer.Serialize(xmlWriter, objectToSerialize, new XmlSerializerNamespaces([XmlQualifiedName.Empty]));
        return stringWriterStream.ToString();
    }

    /// <summary>
    /// Removes all namespaces from an xml element
    /// </summary>
    /// <param name="XElement">The XElement</param>
    /// <returns>The XElement with all namespaces removed</returns>
    private static XElement RemoveAllNamespaces(XElement XElement)
    {
        ArgumentNullException.ThrowIfNull(XElement);

        if (!XElement.HasElements)
        {
            XElement xElement = new(XElement.Name.LocalName)
            {
                Value = XElement.Value
            };

            foreach (XAttribute attribute in xElement.Attributes())
            {
                xElement.Add(attribute);
            }

            return xElement;
        }

        return new XElement(
            XElement.Name.LocalName,
            XElement.Elements().Select(element => RemoveAllNamespaces(element)));
    }

    /// <summary>
    /// Formats the CertificateInfos
    /// </summary>
    /// <param name="XElement">The XElement</param>
    /// <returns>The formatted XElement</returns>
    private static XElement FormatCertificateInfo(XElement xElement)
    {
        ArgumentNullException.ThrowIfNull(xElement);

        List<XElement> scenarioElements = xElement.Descendants("Scenario").ToList();

        bool updatedCertificateInfoElement = false;
        bool updatedArchitectureCertificateInfoElement = false;

        foreach (XElement scenarioElement in scenarioElements)
        {
            // Remove the old CertificateInfos
            // Example of legacy format
            // <CertificateInfos xmlns: a="http://schemas.microsoft.com/2003/10/Serialization/Arrays">
            //    <a:string>WscvSha2</a:string>
            // </CertificateInfos>
            List<XElement> certificateInfoElements = scenarioElement.Descendants("CertificateInfos").ToList();
            foreach (XElement certificateInfoElement in certificateInfoElements)
            {
                List<string> values = certificateInfoElement.Elements()
                    .Where(element => element.Name.LocalName.Equals("String", StringComparison.OrdinalIgnoreCase))
                    .Select(element => element.Value)
                    .ToList();

                // Add the new CertificateInfo
                // Example of new format
                // <CertificateInfo>WscvSha2</CertificateInfo>
                foreach (string value in values)
                {
                    scenarioElement.Add(new XElement("CertificateInfo", value));
                    updatedCertificateInfoElement = true;
                }
            } // foreach certificateInfoElements

            // Example of legacy format
            // <ArchitectureCertificateInfos>
            //     <KeyValueOfstringArrayOfstringty7Ep6D1>
            //         <Key>arm</Key>
            //         <Value>
            //             <string>WscvArmSha2</string>
            //         </Value>
            //     </KeyValueOfstringArrayOfstringty7Ep6D1>
            // </ArchitectureCertificateInfos>
            List<XElement> architectureCertificateInfoElements = scenarioElement.Descendants("ArchitectureCertificateInfos").ToList();
            foreach (XElement architectureCertificateInfoElement in architectureCertificateInfoElements)
            {
                List<XElement> keyValueElements = scenarioElement.Descendants("KeyValueOfstringArrayOfstringty7Ep6D1").ToList();
                foreach (XElement keyValueElement in keyValueElements)
                {
                    string architecture = keyValueElement.Descendants("Key").FirstOrDefault().Value;
                    List<XElement> certificateInfoCollection = keyValueElement.Descendants("Value").ToList();

                    List<string> stringValues = certificateInfoCollection.Elements()
                    .Where(element => element.Name.LocalName.Equals("String", StringComparison.OrdinalIgnoreCase))
                    .Select(element => element.Value)
                    .ToList();

                    // Add the new CertificateInfo
                    // Example of new format
                    // <ArchitectureCertificateInfo ArchitectureType="arm">
                    //     <CertificateInfo>WscvArmSha2</CertificateInfo>
                    // </ArchitectureCertificateInfo>
                    foreach (string stringValue in stringValues)
                    {
                        XAttribute architectureAttribute = new(nameof(ArchitectureType), architecture);
                        XElement certificateInfoElement = new("CertificateInfo", stringValue);

                        scenarioElement.Add(new XElement("ArchitectureCertificateInfo", certificateInfoElement, architectureAttribute));
                        updatedArchitectureCertificateInfoElement = true;
                    }
                }
            } // foreach architectureCertificateInfoElements

            if (updatedCertificateInfoElement)
            {
                certificateInfoElements.Remove();
            }

            if (updatedArchitectureCertificateInfoElement)
            {
                architectureCertificateInfoElements.Remove();
            }
        } // foreach scenarioElements

        return xElement;
    }

    /// <summary>
    /// Format the ScenarioFilter elements
    /// </summary>
    /// <param name="XElement">The XElement</param>
    /// <returns>The formatted xml</returns>
    public static XElement FormatScenarioFilter(XElement xElement)
    {
        XElement formattedXElement = FormatCertificateInfo(xElement);

        List<XElement> scenarioFilterElements = formattedXElement.Descendants("ScenarioFilter").ToList();
        foreach (XElement scenarioFilterElement in scenarioFilterElements)
        {
            List<XElement> keyCollectionElements = scenarioFilterElement.Descendants("Keys").ToList();
            List<string> values = keyCollectionElements.Elements()
                .Where(element => element.Name.LocalName.Equals("String", StringComparison.OrdinalIgnoreCase))
                .Select(element => element.Value)
                .ToList();

            // Update nesting of Keys and strings to flat list of xml
            // Example legacy format
            // <ScenarioFilter>
            //   <Keys>
            //     <string>rs_es_signing</string>
            //   </Keys>
            // </ScenarioFilter>
            //
            // Example new format
            // <ScenarioFilter>
            //   <Branch>rs_es</Branch>
            //   <Branch>rs_es_signing</Branch>
            // </ScenarioFilter>
            if (!keyCollectionElements.IsNullOrEmpty() && !values.IsNullOrEmpty())
            {
                foreach (string value in values)
                {
                    XElement branchElement = new("Branch", value);
                    scenarioFilterElement.Add(branchElement);
                }

                keyCollectionElements.Remove();
            }

            // Remove the redundant collection nesting for Scenarios
            // Example legacy format
            // <ScenarioFilter>
            //   <Scenarios>
            //     <Scenario>
            //       <Name>Scenario1</Name>
            //     </Scenario>
            //     <Scenario>
            //       <Name>Scenario2</Name>
            //     </Scenario>
            //   <Scenarios>
            // </ScenarioFilter>
            //
            // Example new format
            // <ScenarioFilter>
            //   <Scenario>
            //     <Name>Scenario1</Name>
            //   </Scenario>
            //   <Scenario>
            //     <Name>Scenario2</Name>
            //   </Scenario>
            // </ScenarioFilter>
            List<XElement> scenarioCollectionElements = scenarioFilterElement.Descendants("Scenarios").ToList();
            if (!scenarioCollectionElements.IsNullOrEmpty())
            {
                List<XElement> scenarioElements = scenarioCollectionElements.Descendants("Scenario").ToList();
                if (!scenarioElements.IsNullOrEmpty())
                {
                    foreach (XElement scenarioElement in scenarioElements)
                    {
                        XElement newScenarioElement = new("Scenario", scenarioElement);
                        scenarioFilterElement.Add(scenarioElement);
                    }
                }

                scenarioCollectionElements.Remove();
            }
        }

        return formattedXElement;
    }
}