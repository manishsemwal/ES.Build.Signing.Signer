BootStrapCerts is a tool used to bootstrap SSL certificates needed for secure communication with the ESRP service. It pulls certificates from the Azure Key Vault and installs them on the machine. It also installs the root certificates for the ESRP service and any other certificates needed for secure communication.

TODO: Better diagrams

::: mermaid
flowchart LR
    AKV[Azure Key Vault] --> BC[BootStrapCerts]
    BC --> SRC[Root Certificates]
    BC --> SSLC[SSL Certificates]
    SRC --> BC
    SSLC --> BC
    BC --> INST[Installed Certificates]

:::