// <copyright file="ArgsHelper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.SignToolInterceptor;

using ES.Build.Signing.Data;
using ES.Build.Signing.Data.DataModels;
using ES.Build.Signing.Data.Enums;
using ES.Build.Signing.Extensions;
using ES.Build.Signing.SignToolInterceptor.Extensions;

internal class ArgsHelper
{
    public const string LongPathPrefix = @"\\?\";

    // sourced from os/src/tools/sign.cmd and local test certs
    internal Dictionary<string, string> TemplateIDToCertificate { get; } = new()
    {
        ["1.3.6.1.4.1.311.21.8.3380221.16601181.3818162.12495781.947198.6.6508494.5390692"] = "WhdvKitSha2",
        ["1.3.6.1.4.1.311.21.8.3380221.16601181.3818162.12495781.947198.6.8247584.14582420"] = "HalSHa2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.195000.4717730"] = "CsSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.904030.13074811"] = "CsWp2Sha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.914282.15961069"] = "HalWpSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.1727846.4766867"] = "TcbppSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.1849285.5821617"] = "UapFirstSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.1941904.1088204"] = "AmpplSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.3163957.10258795"] = "KitSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.3817013.2540859"] = "WppSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.4032570.5175205"] = "WpStore2CsSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.4167089.4524209"] = "WscvWpSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.4550596.11342367"] = "AppStoreSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.5263787.14645125"] = "WpStore1CsSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.5599124.2478086"] = "WpStore3CsSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.6174361.10866515"] = "ElamSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.6217864.7387975"] = "PplWpSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.6698985.8215648"] = "PPISha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.7132025.4722966"] = "WpplArmSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.7265569.11980042"] = "AmpplArmSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.7439081.16496653"] = "UapThirdSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.7721948.16449548"] = "WscvMSCorpSysAppSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.7834976.7919331"] = "TcbpplArmSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.7841573.14682773"] = "TcbppArmSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.7901015.6217505"] = "CsArmSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.8388153.4771539"] = "iumtcbppSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.8631668.3397906"] = "WtpacSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.8829161.11032221"] = "WscvSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.8874745.5703489"] = "ClrNgenSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.9112938.3721623"] = "TcbppCsWpSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.9243755.16098602"] = "TcbpplArmSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.11027355.6604199"] = "WpplSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.11735367.14840284"] = "UapSecondSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.12029447.14937308"] = "IumppArmSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.12105284.11320240"] = "iumppSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.13213672.3409812"] = "WscvArmSha2",
        ["1.3.6.1.4.1.311.21.8.7587021.751874.11030412.6202749.3702260.207.15549301.15943722"] = "TcbpplSha2",
    };

    internal Scenario[] Scenarios { get; }
    internal EnhancedKeyUsage[] KnownEkus { get; }
    internal CertificateInfo[] CertificateInfos { get; }
    internal CertificateInfo[] P7CertificateInfos { get; }

    internal Scenario DefaultSigningScenario { get; }
    internal Scenario DefaultSigningScenarioPageHash { get; }
    internal Scenario DefaultSigningScenarioP7 { get; }
    internal Scenario[] P7Scenarios { get; }

    /// <summary>
    /// Creates an instance of <see cref="ArgsHelper"/>.
    /// </summary>
    public ArgsHelper()
    {
        // signing specific info
        ScenarioProvider ScenarioProvider = new();
        EkuValueProvider EkuProvider = new();
        CertificateInfoProvider CertificateProvider = new(EkuProvider);

        Scenarios = ScenarioProvider.GetScenarios();
        KnownEkus = EkuProvider.GetEkuValues() ?? [];
        CertificateInfos = CertificateProvider.GetAllCertificateInfos().ToArray();

        DefaultSigningScenario = Scenarios.First(s => s.Name.Equals("WindowsSystemComponent", StringComparison.OrdinalIgnoreCase));
        DefaultSigningScenarioPageHash = Scenarios.First(s => s.Name.Equals("WindowsSystemComponentPagehash", StringComparison.OrdinalIgnoreCase));
        DefaultSigningScenarioP7 = Scenarios.First(s => s.Name.Equals("WindowsSystemComponentP7", StringComparison.OrdinalIgnoreCase));

        P7Scenarios = [.. Scenarios.Where(s => s.P7Info is not null)];
        P7CertificateInfos = [.. P7Scenarios.SelectMany(s => s.CertificateInfos.SelectMany(n => CertificateInfos.Where(c => c.Name.EqualsIgnoreCase(n))))];
    }

    /// <summary>
    /// Gets the index for a parameter,
    /// example if the argument pattern was
    ///     tool.exe verb /p value
    ///
    /// we could pass in "/p" the index which is 1
    /// </summary>
    /// <param name="argName">the arg name to search for</param>
    /// <param name="args">the args from Main</param>
    /// <returns>the index of the arg, or -1 if not found</returns>
    public static int GetArgIndex(string argName, string[] args)
    {
        // check preconditions
        ArgumentException.ThrowIfNullOrWhiteSpace(argName);
        ArgumentNullException.ThrowIfNull(args);
        ArgumentOutOfRangeException.ThrowIfZero(args.Length, nameof(args));

        // get param index
        int i = args.IndexOfItem(argName, StringComparer.OrdinalIgnoreCase);
        if (i == -1)
        {
            // if we used / or - to look, lets try the opposite
            if (argName[0] == '/')
            {
                i = args.IndexOfItem(argName.Replace("/", "-"), StringComparer.OrdinalIgnoreCase);
            }
            else
            {
                i = args.IndexOfItem(argName.Replace("-", "/"), StringComparer.OrdinalIgnoreCase);
            }
        }

        return i;
    }

    /// <summary>
    /// Gets the argument for a parameter after the param search,
    /// example if the argument pattern was
    ///     tool.exe verb /p value
    ///
    /// we could pass in "/p" to get "value"
    /// </summary>
    /// <param name="argName">the arg name to search for</param>
    /// <param name="args">the args from Main</param>
    /// <returns>the arg value or null if no arg is found</returns>
    public static string? GetArgValue(string argName, string[] args)
    {
        // check preconditions
        ArgumentException.ThrowIfNullOrWhiteSpace(argName);
        ArgumentNullException.ThrowIfNull(args);
        ArgumentOutOfRangeException.ThrowIfZero(args.Length, nameof(args));

        // get param index
        int i = GetArgIndex(argName, args);

        // get next value if it is found and safe to do so
        if (i is -1 || args.Length <= i + 1)
        {
            return null;
        }

        return args[i + 1];
    }

    /// <summary>
    /// Checks if we should invoke signer based on the signtool args.
    ///
    /// Generally we match if the following conditions are met:
    /// 1. The verb is "sign"
    /// 2. The /f flag is not present (this is present when signing with a disk cert)
    /// 3. The /a flag is present and no other flags are present (this means to just sign with the best cert, could be us??)
    /// 4. The /r flag is present and the value is "Microsoft Testing Root Certificate Authority 2010" (this is the test root)
    /// 5. The /c flag is present and the value is a template name or template OID we know
    /// 6. The /n flag is present and the value is a subject name we know (this is a wildcard match)
    /// 7. The /u flag is present and the value is an EKU OID we know
    ///
    /// Otherwise we should not invoke signer, and instead fall back to the original call.
    /// </summary>
    /// <param name="args">The args for signtool.</param>
    /// <returns>True if we should invoke signer, false otherwise.</returns>
    public bool ShouldInvokeSigner(string[] args)
    {
        // check preconditions
        ArgumentNullException.ThrowIfNull(args);
        ArgumentOutOfRangeException.ThrowIfZero(args.Length, nameof(args));

        // search for sign verb
        if (args[0].Equals("sign", StringComparison.OrdinalIgnoreCase) is false)
        {
            return false;
        }

        // /f specifies that we are signing with a disk cert, which is not our responsibility
        int fIndex = GetArgIndex("/f", args);
        if (fIndex >= 0)
        {
            return false;
        }

        // /sha1 specifies a specific cert, only signer is using this today to pick the right cert by thumbprint
        int s1Index = GetArgIndex("/sha1", args);
        if (s1Index >= 0)
        {
            return false;
        }

        // generally these folks are looking for a signing cert, and probably intend default windows signing
        int aIndex = GetArgIndex("/a", args);
        if (aIndex >= 0)
        {
            if (GetArgIndex("/r", args) == -1 && GetArgIndex("/c", args) == -1 && GetArgIndex("/n", args) == -1 && GetArgIndex("/u", args) == -1)
            {
                return true;
            }
        }

        // check if we are trying to root to test root, its a partial match, like subject name
        string? rootName = GetArgValue("/r", args);
        if (rootName is not null)
        {
            if ("Microsoft Testing Root Certificate Authority 2010".Contains(rootName, StringComparison.OrdinalIgnoreCase) is true)
            {
                return true;
            }
        }

        string? template = GetArgValue("/c", args);
        if (template is not null)
        {
            // if we have a specified template name that we know
            if (CertificateInfos.Select(t => t.TemplateName).Contains(template, StringComparer.OrdinalIgnoreCase))
            {
                return true;
            }

            // if we have a specified template OID that we know
            if (TemplateIDToCertificate.Keys.Contains(template, StringComparer.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        // check if we are looking for subject names we know about
        string? subjectName = GetArgValue("/n", args);
        if (subjectName is not null)
        {
            if (CertificateInfos.Any(t => t.Subject.ToString().Contains(subjectName, StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }
        }

        // if we have a specified EKU OID that we know
        string? eku = GetArgValue("/u", args);
        if (eku is not null)
        {
            if (KnownEkus.Select(e => e.Value).Contains(eku, StringComparer.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Gives a consistent ordering of certificate infos. It orders them with preference to lower EKU counts
    /// </summary>
    /// <param name="certificateInfos">The certificate infos to order.</param>
    /// <returns>The ordered array of <see cref="CertificateInfo"/>.</returns>
    public CertificateInfo[] OrderCertificateInfos(IEnumerable<CertificateInfo> certificateInfos, bool useP7)
    {
        // we now want only to get the certificate choice that has the least number of total EKUs as that
        // represents the least allowable permissions.
        return certificateInfos
            .OrderBy(c => c.Ekus.Count)
            // lets prefer the correct p7 usage, ideally this is filtered a head of time..... but
            //.ThenBy(c => (c.TestCertificateDetails?.GenerateP7 ?? false) == useP7 ? 0 : 1)
            .ThenBy(c => (P7CertificateInfos.Contains(c) == useP7) ? 0 : 1)
            // prefer non ARM certs if possible, in the event of a tie, see AmpplSha2 <> AmpplArmSha2 (both have 3 ekus)
            .ThenByDescending(c => c.Ekus.Any(e => e.Type.Equals("Arm", StringComparison.OrdinalIgnoreCase)) ? 0 : 1)
            // lets not pick the DRTM cert by accident
            .ThenByDescending(c => c.Name.Equals("DrtmEcc", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            // for consistency (also will devalue the deprecated WP scenarios)
            .ThenBy(c => c.Name)
            .ToArray();
    }

    /// <summary>
    /// Converts a list of EKUs to a certificate infos that have all the EKUs requested.
    /// </summary>
    /// <param name="ekus">The EKUs to search for.</param>
    /// <returns>All certificate infos that have all the EKUs requested; otherwise [].</returns>
    public CertificateInfo[] EkusToCertificateInfos(string[] ekus)
    {
        // check preconditions
        ArgumentNullException.ThrowIfNull(ekus);
        ArgumentOutOfRangeException.ThrowIfZero(ekus.Length, nameof(ekus));

        // we want to find all the certificates that have all the EKUs requested
        List<CertificateInfo> PossibleCertificates = [];
        foreach (CertificateInfo cert in CertificateInfos)
        {
            if (cert.Ekus.Select(e => e.Value).Intersect(ekus).Count() == ekus.Length)
            {
                PossibleCertificates.Add(cert);
            }
        }

        // at this point, PossibleCertificates only contains the certificates that have all the EKUs requested
        // or it is empty
        return PossibleCertificates
            .ToArray();
    }

    /// <summary>
    /// Converts a certificate info name and hash type to a scenario that signer can use to sign.
    /// </summary>
    /// <param name="certificateInfo">The certificate info name.</param>
    /// <param name="hashType">The hash type: file, page, or block.</param>
    /// <param name="useP7">True if we are doing detached signing.</param>
    /// <returns>The scenario that signer can use to sign; otherwise null if no scenario is found.</returns>
    public Scenario CertificateInfosToScenario(CertificateInfo[] certificateInfos, HashType hashType, bool useP7)
    {
        // check preconditions
        ArgumentNullException.ThrowIfNull(certificateInfos);
        ArgumentOutOfRangeException.ThrowIfZero(certificateInfos.Length, nameof(certificateInfos));

        string[] certificateInfoNames = [.. certificateInfos.Select(c => c.Name)!];

        // find all scenarios that matches the cert infos in either the normal or arm cases
        IEnumerable<Scenario> scenarioCertInfoMatches = Scenarios
            .Where(s => s.CertificateInfos.Intersect(certificateInfoNames, StringComparer.OrdinalIgnoreCase).Count() > 0)
            .Concat(Scenarios
                .Where(s => s.ArchitectureCertificateInfos?.SelectMany(a => a.CertificateInfos).Intersect(certificateInfoNames, StringComparer.OrdinalIgnoreCase).Count() > 0)
            )
            .DistinctBy(s => s.Name);

        // find the scenarios that also match the hash type
        IEnumerable<Scenario> scenarioHashMatches = scenarioCertInfoMatches
            .Where(s => s.Hash == hashType)
            .ToList();

        Scenario[] matchedScenarios = scenarioHashMatches
            .ToArray();

        // if we failed to match by hash, lets try general file which is fallback behavior
        if (matchedScenarios.Length is 0)
        {
            matchedScenarios = scenarioCertInfoMatches
                .Where(s => s.Hash == HashType.File)
                .ToArray();
        }

        // filter out non-matching p7, except for default scenario
        matchedScenarios = [.. matchedScenarios.Where(s => s == DefaultSigningScenario || s.P7Info is not null == useP7)];

        Scenario? bestScenario = GetBestScenario(matchedScenarios);

        if (useP7)
        {
            bestScenario =
                bestScenario == DefaultSigningScenario || P7Scenarios.Contains(bestScenario)
                ? DefaultSigningScenarioP7
                // we only support signing with p7 for the default signing scenario, so fail otherwise
                : null;
        }

        return bestScenario;
    }

    /// <summary>
    /// Gets the best scenario from a list of scenarios.
    /// We will choose the scenario with the least number of certificates and
    /// then if there is a tie then least number of EKUs.
    /// </summary>
    /// <param name="scenarios">The list of scenarios to choose from.</param>
    /// <returns>The best scenario; otherwise null if no scenario is found.</returns>
    public Scenario? GetBestScenario(Scenario[] scenarios)
    {
        // check preconditions
        ArgumentNullException.ThrowIfNull(scenarios);

        // there is no best scenario if there are no scenarios
        if (scenarios.Length is 0)
        {
            return null;
        }

        // create a mapping of the Scenarios to CertificateInfos
        Dictionary<Scenario, List<CertificateInfo>> scenarioToCertificateInfos = new();
        foreach (Scenario scenario in scenarios)
        {
            List<CertificateInfo> referenced = new();

            // add direct referenced
            foreach (string certificiateInfoName in scenario.CertificateInfos)
            {
                CertificateInfo found = CertificateInfos.FirstOrDefault(c => c.Name.Equals(certificiateInfoName, StringComparison.OrdinalIgnoreCase));
                if (found is not null)
                {
                    referenced.Add(found);
                }
            }

            // we don't add arm certs references as they skew the results away from the more correct certificates

            // we there are any, save, which it would be weird if this ever was false
            if (referenced.Count is not 0)
            {
                scenarioToCertificateInfos.Add(scenario, referenced);
            }
        }

        // find the scenario with the least certs, then the least EKUs
        Scenario bestScenario = scenarioToCertificateInfos
            // order by the least number of cert infos referenced
            .OrderBy(kvp => kvp.Value.Count)
            // then by the lowest number of EKUs on any referenced cert
            .ThenBy(kvp => kvp.Value.Select(c => c.Ekus.Count).Min())
            // then by the lowest number of special signing attributes
            .ThenBy(kvp => kvp.Key.SignedAttributes?.Count ?? 0)
            // prefer default signing scenarios
            .ThenBy(kvp =>
                kvp.Key == DefaultSigningScenario ? 0
                : kvp.Key == DefaultSigningScenarioPageHash ? 1
                : 2)
            // Sort by name to ensure reliable run to run
            .ThenBy(kvp => kvp.Key.Name)
            // at this point, just take the first as any are equally good
            .Select(kvp => kvp.Key)
            .FirstOrDefault();

        return bestScenario;
    }

    /// <summary>
    /// Gets the best scenario from a list of scenarios based on the sign tool args.
    /// </summary>
    /// <param name="args">The sign tool args.</param>
    /// <returns>The best scenario; otherwise null if no scenario is found.</returns>
    public Scenario? GetBestScenarioFromSignToolArgs(string[] args)
    {
        // check preconditions
        ArgumentNullException.ThrowIfNull(args);
        ArgumentOutOfRangeException.ThrowIfZero(args.Length, nameof(args));

        // get hash type
        HashType hashType = HashType.Block;
        hashType = GetArgIndex("/ph", args) != -1 ? HashType.Page : hashType;
        hashType = GetArgIndex("/nph", args) != -1 ? HashType.File : hashType;

        bool useP7 = GetArgIndex("/p7", args) != -1;

        // generally these folks are looking for a signing cert, and probably intend default windows signing
        int aIndex = GetArgIndex("/a", args);
        if (aIndex >= 0)
        {
            if (GetArgIndex("/c", args) == -1 && GetArgIndex("/n", args) == -1 && GetArgIndex("/u", args) == -1)
            {
                return
                    useP7 ? DefaultSigningScenarioP7
                    : hashType == HashType.Page ? DefaultSigningScenarioPageHash
                    : DefaultSigningScenario;
            }
        }

        // get any subject name filter to refine the search
        string subjectName = GetArgValue("/n", args);
        CertificateInfo[] subjectNameCertificateInfos = [];
        if (subjectName is not null)
        {
            subjectNameCertificateInfos = CertificateInfos
                .Where(c => c.Subject?.ToString().Contains(subjectName, StringComparison.OrdinalIgnoreCase) is true)
                .ToArray();
        }

        string template = GetArgValue("/c", args);
        CertificateInfo[] templateCertificateInfos = [];
        CertificateInfo[] templateOIDCertificateInfos = [];
        if (template is not null)
        {
            // template names should not have spaces so trim any spaces
            template = template.Replace(" ", "");

            templateCertificateInfos = CertificateInfos
                .Where(c => c.TemplateName?.Equals(template, StringComparison.OrdinalIgnoreCase) is true)
                .ToArray();

            templateOIDCertificateInfos = CertificateInfos
                .Where(c => TemplateIDToCertificate.TryGetValue(template, out string templateName) && c.Name.Equals(templateName, StringComparison.OrdinalIgnoreCase))
                .ToArray();

            if (useP7)
            {
                templateOIDCertificateInfos = [.. templateOIDCertificateInfos, CertificateInfos.First(c => c.Name == "WscvSha2p7")];
            }
        }

        // find the scenario based on EKU OID
        string eku = GetArgValue("/u", args);
        CertificateInfo[] ekuCertificateInfos = [];
        if (eku is not null)
        {
            ekuCertificateInfos = EkusToCertificateInfos([eku]);
        }

        // there was no actual specification that got us here, this shouldn't normally happen, but...
        if (subjectNameCertificateInfos.Length is 0 &&
            templateCertificateInfos.Length is 0 &&
            templateOIDCertificateInfos.Length is 0 &&
            ekuCertificateInfos.Length is 0)
        {
            return null;
        }

        IEnumerable<CertificateInfo> possible = CertificateInfos;
        if (subjectNameCertificateInfos.Length > 0)
        {
            possible = possible.Intersect(subjectNameCertificateInfos);
        }
        if (templateCertificateInfos.Length > 0)
        {
            possible = possible.Intersect(templateCertificateInfos);
        }
        if (templateOIDCertificateInfos.Length > 0)
        {
            possible = possible.Intersect(templateOIDCertificateInfos);
        }
        if (ekuCertificateInfos.Length > 0)
        {
            possible = possible.Intersect(ekuCertificateInfos);
        }

        CertificateInfo[] possibleCertificateInfos = OrderCertificateInfos(possible, useP7);
        if (possibleCertificateInfos.Length > 0)
        {
            return CertificateInfosToScenario(possibleCertificateInfos, hashType, useP7);
        }

        // we didn't find anything reasonable, hmm....
        return null;
    }

    /// <summary>
    /// Converts a signing Scenario into args for signer that will invoke that scenario.
    /// </summary>
    /// <param name="scenario">The scenario to invoke.</param>
    /// <param name="args">The args from Main.</param>
    /// <returns>The args for signer that will invoke the scenario.</returns>
    public string[] GetSignerArgs(Scenario scenario, string[] args)
    {
        // check preconditions
        ArgumentNullException.ThrowIfNull(scenario);
        ArgumentNullException.ThrowIfNull(args);
        ArgumentOutOfRangeException.ThrowIfZero(args.Length, nameof(args));

        // file unrooted files and add long path support
        string file = args.Last();

        if (Path.IsPathRooted(file) is false)
        {
            file = Path.Combine(Environment.CurrentDirectory, file);
        }

        if (file.StartsWith(LongPathPrefix) is false)
        {
            file = LongPathPrefix + file;
        }

        return [
            "authenticode",
            "-s", scenario.Name!,
            "-f", file
            ];
    }
}
