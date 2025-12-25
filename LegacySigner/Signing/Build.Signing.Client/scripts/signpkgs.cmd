@REM
@REM Copyright (c) Microsoft Corporation.  All rights reserved.
@REM
@echo off
REM Echo ON is commented, to fix bug 10871936, which causes build break due to Updategen failure.
@REM if [%_ECHOON%]==[1] echo on

setlocal enabledelayedexpansion
set ERROR_CODE=0

if /I "%1"=="/h" goto :__Usage
if /I "%1"=="/?" goto :__Usage

REM
REM To support multi phase build, we consume a /build2 flag
REM that allows us to sign only those packages that are new
REM or have been altered since the first signing occurred.
REM
REM The default behavior if no /build* flag is passed is to
REM assume build1
REM
set SIGN_BUILD_PHASE=1

REM
set PRSSUBMIT_FLAGS=%PRSSUBMIT_FLAGS% -allowduplicates
REM 
REM /TEMPORARY WORKAROUND

if defined MOCK_WMBUILD goto :__Done

call :__ParseParameters %*
if not "%ERROR_CODE%"=="0" goto :__Error

if "%BUILD_FLAVOR%"=="" (
    set BUILD_FLAVOR=%_BuildArch%%_BuildType%
    echo /flavor: argument not specified. Defaulting to !BUILD_FLAVOR!.
)

if "%FAKE_SUBMIT%"=="1" (
  set PRSSUBMIT_FLAGS=%PRSSUBMIT_FLAGS% -nosubmit
  set REPACK_FLAGS=/compress:None
)

REM If doing flight always signign or given a list when signing is not enabled
REM then move to flight always mode for package signing.
if not "%ENABLE_PRS_SIGN_DEVICE%"=="1" (
    echo Enabling /flightcontainersalways to support RS2 deployment ComDB and WindowsUpdate changes
    set FLIGHT_SIGN_CONTAINERS=1

    REM Set the flags to indicate this is a only containers call and turn on flight signing
    set ONLY_CONTAINERS=1
    set ENABLE_PRS_SIGN_DEVICE_FLIGHT=1
) else (
    if "%FLIGHT_SIGN_CONTAINERS%"=="1" (
        Echo Changing to flight sign containers only as /flightcontainersalways was passed and this build support resigning
       
        set ENABLE_PRS_SIGN_DEVICE_FLIGHT=1
        set ONLY_CONTAINERS=1
    )
)

REM If ENABLE_PRS_SIGN_DEVICE_PRODUCTION is set then call PRSSubmit with -production argument
REM causing it to use 600 series mappings.
REM If ENABLE_PRS_SIGN_DEVICE_FLIGHT is set then call PRSSubmit with -flight argument
REM causing it to use the flight certs
REM If both are set then error out
if "%ENABLE_PRS_SIGN_DEVICE_PRODUCTION%"=="1" (
    if "%ENABLE_PRS_SIGN_DEVICE_FLIGHT%"=="1" (
        echo ERROR: Cannot have both ENABLE_PRS_SIGN_DEVICE_PRODUCTION and ENABLE_PRS_SIGN_DEVICE_FLIGHT set in the POD.&&set ERROR_CODE=1&&goto :__Error
    )
)

if "%ENABLE_PRS_SIGN_DEVICE_PRODUCTION%"=="1" (
    echo Setting the production flag for signing because ENABLE_PRS_SIGN_DEVICE_PRODUCTION is set.
    set PRSSUBMIT_FLAGS_OS=%PRSSUBMIT_FLAGS% -production
    set PRSSUBMIT_FLAGS_PKGS=%PRSSUBMIT_FLAGS% -production
    set CATALOG_CERT_ID=623
    set PACKAGE_CERT_ID=401
) ELSE if "%ENABLE_PRS_SIGN_DEVICE_FLIGHT%"=="1" (
    echo Setting the flight flag for signing because ENABLE_PRS_SIGN_DEVICE_FLIGHT is set.
    set PRSSUBMIT_FLAGS_OS=%PRSSUBMIT_FLAGS% -flight
REM Not adding -flight to PRSSUBMIT_FLAGS_PKGS for now since we always want to PRSS sign them for MU/WU compat
    set CATALOG_CERT_ID=556021223
    set PACKAGE_CERT_ID=401
) ELSE (
    REM Preproduction signing does not have a unique flag, its the default
    echo Production flag and flight flag will NOT be specified for signing.
    set CATALOG_CERT_ID=223
    set PACKAGE_CERT_ID=401
)

REM Setup the temporary working location for unpacking/signing/repacking
REM
REM Note: We build the path to the /build1 signing unpack
REM location to use for diff signing in /build.  UNPACK_ROOT
REM and UNPACK_ROOT_PHASE1 need to be updated together if either
REM is changed.
REM
set UNPACK_ROOT_PHASE1=%TEMP%\SignPkgs.%_TGTOS%.%BUILD_FLAVOR%\1
set UNPACK_ROOT=%TEMP%\SignPkgs.%_TGTOS%.%BUILD_FLAVOR%\%SIGN_BUILD_PHASE%
call removedirectory.bat %UNPACK_ROOT%
mkdir %UNPACK_ROOT%

REM Get far enough into the script that we have the input file or have generated the input file.  This
REM allows the input files to be used to modify Wrapper spec generation in BuildXL
if /i "%BUILDTYPE%"=="chk" (
    echo Skipping signing for chk packages...
    goto :__Done
)

set SkipSigning=1

if defined BuildTracker.JobQueue.SyncDateTime.ISO8601 (
    set SkipSigning=
)

if defined OFFICIAL_BUILD_MACHINE (
    set SkipSigning=
)

if defined SkipSigning (
    echo Skipping signing on non-official build
    goto :__Done
)

if "%PKG_LIST%"=="" (
    REM OEM packages need to be flight signed to work on RELOSH devices. We don't want the BSP
    REM team to have to flight sign packages before checking them in so we have a resign step
    if defined GENERATE_SIGNINFO_FILES (
        REM Flight signing is only supported on lab machines so make sure we run in lab context
        if defined BuildTracker.JobQueue.SyncDateTime.ISO8601 (
            if "%SIGN_BUILD_PHASE%"=="1" (
                call :__BuildOemPackageList
                if not "%ERROR_CODE%"=="0" goto :__Error
                if not exist !PKG_LIST_OEM! echo Error - OEM package list file "!PKG_LIST_OEM!" doesn't exist&&set ERROR_CODE=1&&goto :__Error

                echo Resignign the OEM packages as this is a resign removal enabled branch
                SET PKG_LIST=!PKG_LIST_OEM!

                REM Per PI OEM production packages should be signed to flight for relosh and never signed to (pre)production.
                ECHO Forcing flight signing for OEM package signing.
                set PRSSUBMIT_FLAGS_OS=%PRSSUBMIT_FLAGS% -flight
                REM Not adding -flight to PRSSUBMIT_FLAGS_PKGS for now since we always want to PRSS sign them for MU/WU compat
                set CATALOG_CERT_ID=556021223
                REM Not setting PACKAGE_CERT_ID as we want the branch signing configuration to pick the cert id
            ) else (
                echo Resign removal enabled branch. Skipping resigning of packages outside of phase 1, current phase is %SIGN_BUILD_PHASE%
                goto :__Done
            )
        ) else (
            echo Resign removal enabled branch not running on lab machine, skipping flight resigning.
            goto :__Done
        )
    ) else (
        REM Generate the package list from FM if no list is specified
        call :__BuildPackageList
        if not "%ERROR_CODE%"=="0" goto :__Error
        if not exist %PKG_LIST% echo ERROR: package list file "%PKG_LIST%" doesn't exist&&set ERROR_CODE=1&&goto :__Error
    )
)

echo Production signing all packages listed in file %PKG_LIST%, using %UNPACK_ROOT% for all temporary files

if not "%ONLY_CONTAINERS%"=="" (
    echo Only signing containers.
    echo Building %UNPACK_ROOT%\package_sign.csv from %PKG_LIST%
    del %UNPACK_ROOT%\package_sign.csv
    for /F %%i in (%PKG_LIST%) do echo %%i,%PACKAGE_CERT_ID%>> %UNPACK_ROOT%\package_sign.csv
    goto :__SignContainers
)

REM Unpacking all the packages
call :__Unpack %PKG_LIST%
if not "%ERROR_CODE%"=="0" goto :__Error

if not "%ONLY_CATSANDCONTAINERS%"=="" (
    echo Skipping resigning files embedded in cab
    goto :__SignCats
)

REM Embedded signing all the files which require embedded signature
set PRSSUBMIT_FLAGS=%PRSSUBMIT_FLAGS_OS%
if exist %UNPACK_ROOT%\embedded_sign.csv call :__PRSSign %UNPACK_ROOT%\embedded_sign.csv
if not "%ERROR_CODE%"=="0" goto :__Error

REM if all input packages are diff packages, rebuilding/signing catalog files and repacking packages will be skipped
if not exist %UNPACK_ROOT%\pkgmap.csv goto :__SignContainers

REM Update the manifests for every unpacked package - this will end up being a no-op for SPKGs
for /F "delims=, tokens=1,2" %%i in (%UNPACK_ROOT%\pkgmap.csv) do call :__UpdateManifests %%j
if not "%ERROR_CODE%"=="0" goto :__Error

REM Rebuilding catalog files for those directories need to be repacked
for /F "delims=, tokens=1,2" %%i in (%UNPACK_ROOT%\pkgmap.csv) do call :__RefreshCatalogs %%j\content.cdf
if not "%ERROR_CODE%"=="0" goto :__Error

:__SignCats
REM Resigning all the catalog files
call :__PRSSign %UNPACK_ROOT%\catalogs.csv
if not "%ERROR_CODE%"=="0" goto :__Error

REM Repacking packages and overwrite the input packages
call :__Repack %UNPACK_ROOT%\pkgmap.csv
if not "%ERROR_CODE%"=="0" goto :__Error

:__SignContainers

if not exist %UNPACK_ROOT%\package_sign.csv goto :__SkipSignContainers

echo Signing containers...

REM Resigning all the generated packages
set PRSSUBMIT_FLAGS=-allowduplicates %PRSSUBMIT_FLAGS_PKGS%
call :__PRSSign %UNPACK_ROOT%\package_sign.csv
if not "%ERROR_CODE%"=="0" goto :__Error

:__SkipSignContainers
echo All packages are signed successfully

rem Touch the pkg_list to update its modified timestamp.  Any packages modified after this
rem point will be resigned during build2's diff sign
call touch "%PKG_LIST%"

rem Copy files list to binary root so it gets published
mkdir %BINARY_ROOT%\SignPkgs.%_TGTOS%.%BUILD_FLAVOR%\%SIGN_BUILD_PHASE%\
copy %UNPACK_ROOT%\* %BINARY_ROOT%\SignPkgs.%_TGTOS%.%BUILD_FLAVOR%\%SIGN_BUILD_PHASE%\

goto :__Done

:__ParseParameters
    set ERROR_CODE=0
    if "%1"=="" goto :EOF
    set PARAM=%1
    if /I "%PARAM:~0,14%"=="/catalog_cert:" set CATALOG_CERT_ID=%PARAM:~14%&&goto :__NextParam
    if /I "%PARAM:~0,14%"=="/package_cert:" set PACKAGE_CERT_ID=%PARAM:~14%&&goto :__NextParam
    if /I "%PARAM%"=="/nosubmit" set FAKE_SUBMIT=1&&goto :__NextParam
    if /I "%PARAM%"=="/packagelist" set GEN_PACKAGELIST=1&&goto :__NextParam
    if /I "%PARAM%"=="/noembedsign" set NO_EMBED_SIGN=1&&goto :__NextParam
    if /I "%PARAM%"=="/build1" set SIGN_BUILD_PHASE=1&&goto :__NextParam
    if /I "%PARAM%"=="/build2" set SIGN_BUILD_PHASE=2&&goto :__NextParam
    if /I "%PARAM%"=="/onlycontainers" set ONLY_CONTAINERS=1&&goto :__NextParam
    if /I "%PARAM%"=="/flightcontainersalways" set FLIGHT_SIGN_CONTAINERS=1&&goto :__NextParam
    if /I "%PARAM%"=="/onlycatscontainers" set ONLY_CATSANDCONTAINERS=1&&goto :__NextParam
    if /I "%PARAM:~0,13%"=="/prsslogpath:" set PRSS_LOG_PATH=%PARAM:~13%&&goto :__NextParam
    if /I "%PARAM:~0,8%"=="/flavor:" set BUILD_FLAVOR=%PARAM:~8%&&goto :__NextParam
    if /I "%PARAM:~0,1%"=="/" echo ERROR:Unknown parameter "%PARAM%"&&set ERROR_CODE=1&&goto :EOF
    if "%PKG_LIST%"=="" set PKG_LIST=%PARAM%&&goto :__NextParam
    echo ERROR: More than one package list file is specified: "%PKG_LIST%" and "%PARAM%"&&set ERROR_CODE=1&&goto :EOF
:__NextParam
    shift
    goto :__ParseParameters

rem
rem Here we need to filter out the packages which exist in %MOBILE_CORE_PKG_LIST%.
rem What makes this problem tricky is the fact that the entries in  %MOBILE_CORE_PKG_LIST%
rem may have a prefix, e.g., packages\Microsoft.MobileCore.Prod.EFIESP.spkg.
rem
rem Therefore we need to search for a substring and if we'll find the match
rem then ignore that entry.
rem

:__FilterMobileCorePkgs
    for /F %%i in (%MOBILE_CORE_PKG_LIST%) do (
      set CUR_VALUE=%%i
      set MATCH=%~nx1
      set EMPTY_STR=

      rem Do the search'n'replace.
      call set CUR_VALUE=%%CUR_VALUE:!MATCH!=!EMPTY_STR!%%

      rem If the values are not identical after the replacement, i.e.,
      rem match was found then this is one of the packages which needs
      rem to be filtered out.
      if /I not "!CUR_VALUE!"=="%%i" goto :EOF
    )
    echo %1>> %PKG_LIST%
    goto :EOF

:__BuildPackageList
    echo No input package list specified, generating production package list based on CompDB generated for current Phase of build

    set ERROR_CODE=1
    REM Generate CompDB based on Build Phase
    set _PHASECOMPDB=%BINARY_ROOT%\UUP\Phone\CompDB\PhaseIPhoneBuildCompDB.xml

    REM Do not use NONCRIT for this check since NONCRIT is always set to 1 in build window
    if "%SIGN_BUILD_PHASE%"=="2" (
        set _PHASECOMPDB=%BINARY_ROOT%\UUP\Phone\CompDB\PhaseIIPhoneBuildCompDB.xml
    )

    REM call CompDBTool to get the list of packages for PRS Signing from Build CompDB
    set PKG_LIST_TMP=%UNPACK_ROOT%\packages_tmp.lst

    REM call CompDBPubTool to get the list of packages for PRS Signing 
    call %BINARY_ROOT%\TestTools\CompDBTool PRSSigningList %_PHASECOMPDB% /OutputFile:%PKG_LIST_TMP% /MSPackageRoot:%BINARY_ROOT%\Prebuilt
    set MS_FM=%BINARY_ROOT%\DeviceImaging\MicrosoftPhoneFM.xml
    if not "%ERRORLEVEL%"=="0" echo ERROR: CompDBTool.exe failed to generate package list using %_PHASECOMPDB% &&goto :EOF

    set PKG_LIST=%UNPACK_ROOT%\packages.lst
    set MOBILE_CORE_PKG_LIST=%~dp0signpkgs_mobilecore.txt
    for /F %%i in (%PKG_LIST_TMP%) do call :__FilterMobileCorePkgs %%i

    if not exist %PKG_LIST% (
        echo No package list generated at %PKG_LIST%
    ) else (
        echo Input package list generated as %PKG_LIST%
    )

    set ERROR_CODE=0
    goto :EOF

:__BuildOemPackageList
    set ERROR_CODE=1
    REM Generate OEM Package list based on Build Phase
    set _PHASECOMPDB=%BINARY_ROOT%\UUP\Phone\CompDB\PhaseIPhoneBuildCompDB.xml

    REM Set the OEM package list file name
    set PKG_LIST_OEM=%UNPACK_ROOT%\oempackages.lst

    REM call CompDBTool to get the list of OEM packages 
    call CompDBTool OemSigningList %_PHASECOMPDB% /OutputFile:%PKG_LIST_OEM% /MSPackageRoot:%BINARY_ROOT%\Prebuilt
    if not "%ERRORLEVEL%"=="0" echo ERROR: CompDBTool.exe failed to generate oem package list using %_PHASECOMPDB% &&goto :EOF

    echo Input oem package list generated as %PKG_LIST_OEM%

    set ERROR_CODE=0
    goto :EOF

:__Unpack
    REM ThreadedPack builds pkgmap.csv, catalogs.csv, embedded_sign.csv and package_sign.csv internally.

    REM unpacking
    if "%FAKE_SUBMIT%"=="" (
        ECHO ThreadedPack -unpack -sourceFile:%1 -destinationPath:%UNPACK_ROOT% -packageCertId:%PACKAGE_CERT_ID% -catalogCertId:%CATALOG_CERT_ID%
        call ThreadedPack -unpack -sourceFile:%1 -destinationPath:%UNPACK_ROOT% -packageCertId:%PACKAGE_CERT_ID% -catalogCertId:%CATALOG_CERT_ID%
    ) else (
        ECHO ThreadedPack -unpack -mock -sourceFile:%1 -destinationPath:%UNPACK_ROOT% -packageCertId:%PACKAGE_CERT_ID% -catalogCertId:%CATALOG_CERT_ID%
        call ThreadedPack -unpack -mock -sourceFile:%1 -destinationPath:%UNPACK_ROOT% -packageCertId:%PACKAGE_CERT_ID% -catalogCertId:%CATALOG_CERT_ID%
    )

    REM fail if something goes wrong
    if not "%ERRORLEVEL%"=="0" echo ERROR: Failed to unpack package %1 to directory %UNPACK_DIR%&&set ERROR_CODE=%ERRORLEVEL%&& goto :EOF

    goto :EOF

:__UpdateManifests
    echo Updating manifests for package unpacked at: %1
    call PkgSignTool update %1

    REM fail if something goes wrong
    if not "%ERRORLEVEL%"=="0" echo ERROR: Failed to update unpacked package in directory %1&&set ERROR_CODE=%ERRORLEVEL%&& goto :EOF

    goto :EOF

:__RefreshCatalogs
    echo Updating catalog file using CDF file %1

    REM Rebuilding the catalog file
    call makecat.exe %1

    REM fail if somehting goes wrong
    if not "%ERRORLEVEL%"=="0" echo ERROR: Failed to recreate catalog with input file %1&&set ERROR_CODE=%ERRORLEVEL%

    goto :EOF

:__PRSSign
    REM If running on a POD then output the logs to POD log folder else the script will default to BINARY_ROOT
    if defined BuildTracker.JobQueue.SyncDateTime.ISO8601 (
        call setpublishlogdir.bat
        set LOGFILEPATH=!LOGPUBLISHROOT!\PRSSubmitLogs
    ) else (
        set LOGFILEPATH=%BINARY_ROOT%\PRSSubmitLogs
    )

    REM If custom PRSS log path is set by /prsslogpath option, it overrides LOGFILEPATH
    if defined PRSS_LOG_PATH (
        set LOGFILEPATH=%PRSS_LOG_PATH%
    )

    set SIGNING_ARGS=%PRSSUBMIT_FLAGS% -logfile:%LOGFILEPATH%\PkgSign.%_TGTOS%.%BUILD_FLAVOR%_TIME.csv %*
    echo Calling PRS signing tool with commandline parameter "%SIGNING_ARGS%"

    REM call PRSS sign tool
    call PRSSubmit %SIGNING_ARGS%

    REM fail if something goes wrong
    if not "%ERRORLEVEL%"=="0" echo ERROR: PRS signing tool failed&&set ERROR_CODE=%ERRORLEVEL%

    goto :EOF

:__Repack
    if "%FAKE_SUBMIT%"=="" (
        ECHO ThreadedPack -repack -sourceFile:%1
        call ThreadedPack -repack -sourceFile:%1
    ) else (
        ECHO ThreadedPack -repack -mock -sourceFile:%1  
        call ThreadedPack -repack -mock -sourceFile:%1  
    )

    REM fail if somehting goes wrong
    if not "%ERRORLEVEL%"=="0" (
        echo ERROR: Failed repacking.
        set ERROR_CODE=%ERRORLEVEL%
    )

    goto :EOF
    
:__CertInstallError
    echo Failed to install one or more of the necessary flight identity certs
    set ERROR_CODE=1
    goto :__Exit

:__Error
    echo Error occured during signing, check the output message for detailed information
    goto :__Exit

:__Usage
    echo SignPkgs.cmd is a script to production sign the given list of packages
    echo Usage:
    echo   SignPkgs.cmd [/catalog_cert:^<cert_id^>] [/package_cert:^<cert_id^>] [/nosubmit] [/keepfiles] [^<path_to_package_list^>]
    echo     "/catalog_cert:<cert_id>": Specify the certificate ID for catalog files, default value is %CATALOG_CERT_ID%
    echo     "/package_cert:<cert_id>": Specify the certificate ID for package files, default value is %PACKAGE_CERT_ID%
    echo     "/nosubmit":               Going through the process but not submitting the files for actual production signing
    echo     "/keepfiles":              Keeping the temp files for debugging purpose even if succeeded
    echo     "/prsslogpath:<path>":     Specify the path to store log files, default value is %BINARY_ROOT%\PRSSubmitLogs (for private) or publish root (build system)
    echo     "/onlycontainers"          Only sign the containers in the list of packages, skip any catalog or embed signing
    echo     "/flightcontainersalways"  Always apply flight signatures to the packages
    echo     "/onlycatscontainers"      Only resign the catalog files and packages, skipping resigning of files in packages
    echo     "<path_to_package_list>":  A text file listing all the packages to be signed, when not specified, a list will be built from the %%BINARY_ROOT%%

:__Done
    set ERROR_CODE=0

:__Exit
    endlocal&&exit /b %ERROR_CODE%
