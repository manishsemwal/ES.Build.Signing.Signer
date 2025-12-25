Strong name signing for managed assemblies is a way to ensure that a .NET assembly comes from a trusted source and has not been tampered with. It involves signing the assembly with a digital signature that includes a public key and a hash of the assembly's contents. When the assembly is loaded, the runtime can verify that the assembly's signature matches the contents of the assembly, indicating that the assembly has not been modified since it was signed.

A strong name signature requires a windows public key otherwise the PRSS branches will reject the signing attempt.

Strong name signing can be useful in scenarios where you need to guarantee the authenticity and integrity of a .NET assembly, such as when you are deploying an application or library that will be distributed to other users or organizations. It can also be a requirement for using certain .NET technologies or for integrating with other systems.

To strong name sign a .NET assembly, you need a key pair consisting of a private key for signing and a public key for verification. You can create your own key pair using the sn.exe tool provided with the .NET Framework SDK, or you can obtain a key pair from a trusted certificate authority (CA).

Once you have a key pair, you can use the Assembly Linker tool (al.exe) to sign the assembly. The Assembly Linker generates a new assembly file that includes the strong name signature based on the key pair and the hash of the original assembly's contents. The new assembly can be distributed along with the original assembly and other required files.

To use a strong named assembly in your application or library, you need to reference it by its fully qualified assembly name, which includes the assembly's name, version, culture, and public key token. The public key token is a shortened version of the public key used for verification, and is derived from the full public key by hashing it and taking a subset of the bytes.

In summary, strong name signing is a way to provide assurance that a .NET assembly comes from a trusted source and has not been tampered with. It involves signing the assembly with a digital signature that includes a public key and a hash of the assembly's contents, and can be useful in scenarios where authenticity and integrity are important.