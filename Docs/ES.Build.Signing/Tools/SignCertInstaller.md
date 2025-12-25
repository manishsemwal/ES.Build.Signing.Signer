SignCertInstaller is a tool that installs digital certificates into the local machine's certificate store. These certificates are necessary for authenticode signing and strong name signing of code. The tool takes input in the form of a JSON file that contains information about the certificates to be installed, including their location in the Azure Key Vault and any associated passwords.

The tool retrieves the certificate information from the Azure Key Vault using the Azure Key Vault API. It then installs the certificates in the local machine's certificate store using the Windows API CertAddCertificateContextToStore.

TODO: Better graphs

::: mermaid
graph TD;
    A[Azure Key Vault]-->B[SignCertInstaller];
    B-->C[Local Certificate Store];
:::