# Introduction 
Tool to install signing certificates based on a build config. 


## Getting Started

1.	Start BootstrapCerts\BootstrapCerts.sln.
1.	Add code logic to BootstrapCerts.Lib.
1.	Do not add code logic to BootstrapCerts.cs... this should just be a simple command line pass-through.
1.	Add or update tests in BootstrapCerts.Tests project to cover new functionality.


## Version
** v. 2.1.0 


## Contribute

For guidelines on contributing please read [CONTRIBUTING.md](https://microsoft.visualstudio.com/DefaultCollection/OSGTools/_git/Signing.BootStrapCerts?path=/CONTRIBUTING.md).


## Usage
    Usage:
      BootstrapCerts.dll [<arguments> | @responseFile ...]
    
    Description:
      Loads the first available build configuration file specified in MergedConfigFiles and calls SignCertInstaller to install certificates based on the config values.

      If MaxWaitTime is set, it will wait up to that number of seconds for a valid merged config file to appear.

      If no merged config file is available, it will load a configuration from DefaultConfigFile
    Arguments:
      /Clean:<Boolean>                 Optional, default: False
        Invokes SignCertInstaller in 'clean' mode, which removes certificates instead of installing them.
    
      /DefaultConfigFile:<String>      Optional, default: %RazzleToolPath%\build-default.config
        A default configuration file to use in IC scenarios or when a merged config is not expected.

        The default value is %RazzleToolPath%\build-default.config
          alias: /def
    
      /Installer:<LongFileInfo>        Optional, default: %OSBuildToolsRoot%\SignCertInstaller\SignCertInstaller.exe
        The path to SignCertInstaller, including file name.
    
      /MaxWaitTime:<Int32>             Optional, default: 0
        The maximum number of seconds to wait for a valid merged config file before reverting to the default config.

        The default value is '0', meaning that BootstrapCerts will attempt to run immediately with those configs already present.
          aliases: /wait, /w
    
      /MergedConfigFiles:<String[]>    Optional
        The paths to one or more files that a complete build config can be read from.

        BootstrapCerts will wait up to the value of MaxWaitTime, if set, until one of these is found before attempting to install certificates.Deafult values are: %BUILD_CONFIG_FILE%, %OSBUILDTOOLSROOT%\timebuild\timebuild-merged.config, and %OBJECT_ROOT%\%_BuildAlt%\build-exe-merged.config
          aliases: /configs, /cfg
    
      /UserConfigFile:<LongFileInfo>   Optional
        A text file, in the same format as the build configuration files, that contains custom default values for BootstrapCerts.

        If supplied, the values in this file override the defaults from the application, but are overridden by anything on the actual command line.
          alias: /uc
    
      /WhatIf:<Boolean>                Optional, default: False
        Writes the complete command that would call SignCertInstaller to Standard Out but does not call SignCertInstaller.
    
    Common Arguments:
      /DumpArguments:<StreamWriter>    Optional
        The file to which all arguments, except this one, will be dumped
    
      /Help:<Boolean>                  Optional, default: False
        Display full help and exit
          alias: /??
    
      /Logo:<Boolean>                  Optional, default: False
        Signal that the command may display its "Logo"
    
      /UsageSummary:<Boolean>          Optional, default: False
        Display usage summary and exit
          aliases: /?, /h
    
      /Verbose:<Boolean>               Optional, default: False
        Turn on verbose output
          alias: /v
    
      /WaitForDebugger:<Boolean>       Optional, default: False
        Optionally wait for a debugger to attach to the process
          alias: /wfd
    
      /WarningsAsErrors:<Boolean>      Optional, default: False
        Treat warnings as errors
          alias: /WX
    
    Tracing:
      Provider Name: Microsoft.Internal.Windows.Build.Signing.CertInstallation.BootstrapCerts
      Provider GUID: {8f98261b-7878-5284-869b-fdcba15fe249}