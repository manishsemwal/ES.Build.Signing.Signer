
Signer is a tool used for preparing inputs for [[ESRPClient]], managing the call to ESRPClient, and reporting any errors received from ESRPClient. Signer handles logging and telemetry for Windows Build signing operations and is responsible for strong name signing for managed assemblies.

Signer does [[Authenticode Signing]] and [[Strong Name Signing]]

In addition to preparing inputs for [[ESRPClient]], Signer also manages the creation of SignInfoFiles, which describe the file locations and scenarios used to Authenticode sign each file. These files are placed in %_NTTREE%\signinfo and can be used for gaining insight into what files were signed and how they were signed in each build.

Signer uses ETW and AppInsights for logging telemetry. The telemetry data is used to monitor the performance of the signing process and to detect any issues that may arise. Changes to Signer are automatically recorded and can be quickly rolled back if necessary. Signer also handles routing of ESRP service failures to the owning team, containing enough information for them to diagnose any service issues.

TODO: Better Diagrams

#### DataFlow Diagram

::: mermaid
flowchart TD
  A[Prepare Inputs] --> B[Call ESRPClient]
  B --> C[Report Errors from ESRPClient]
  A --> D[Create SignInfoFiles]
  D --> E[Log to ETW and AppInsights]
  C --> E
  E --> F[Monitor Performance and Detect Issues]
  F --> G[Record Changes and Rollback If Necessary]
  G --> H[Route ESRP Service Failures to Owning Team]
:::
