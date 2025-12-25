// <copyright file="FileMetadata.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

// Ignore Spelling: Metadata

namespace ES.Build.Signing.Data;

/// <summary>
/// Specifies additional info for the files to sign.
/// </summary>
public class FileMetadata
{
    /// <summary>
    /// Gets or sets the authenticated attributes file path.
    /// </summary>
    /// <remarks> Used when additional attributes are passed in a file instead of being included in the command directly.</remarks>
    // TODO: Write a test which uses this property.
    public string? AuthenticatedAttributesFile { get; set; }

    /// <summary>
    /// Gets or sets the author of the file.
    /// </summary>
    public string? Author { get; set; }

    /// <summary>
    /// Gets or sets the email address of the file.
    /// </summary>
    public string? EmailAddress { get; set; }

    /// <summary>
    /// Gets or sets the description of the file.
    /// </summary>
    public string? FileDescription { get; set; }

    /// <summary>
    /// Gets or sets the name of the file.
    /// </summary>
    public string FileName { get; set; }

    /// <summary>
    /// Gets or sets the verison of the file.
    /// </summary>
    public string? FileVersion { get; set; }

    /// <summary>
    /// Gets or sets the internal name of the file.
    /// </summary>
    public string? InternalName { get; set; }

    /// <summary>
    /// Gets or sets the language of the file.
    /// </summary>
    public string? Language { get; set; }

    /// <summary>
    /// Gets or sets the original filename of the file.
    /// </summary>
    public string? OriginalFilename { get; set; }

    /// <summary>
    /// Gets or sets the product name of the file.
    /// </summary>
    public string? Product { get; set; }

    /// <summary>
    /// Gets or sets the product version of the file.
    /// </summary>
    public string? ProductVersion { get; set; }

    /// <summary>
    /// Gets or sets the publish time of the file.
    /// </summary>
    public string? PublishTime { get; set; }

    /// <summary>
    /// Gets or sets the source URL of the file.
    /// </summary>
    public string? SourceUrl { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="FileMetadata"/> class.
    /// </summary>
    /// <param name="fileName">Name of the file.</param>
    /// <param name="internalName">Internal name of the file.</param>
    /// <param name="fileVersion">Verison of the file.</param>
    /// <param name="fileDescription">Description of the file.</param>
    /// <param name="product">Product name of the file.</param>
    /// <param name="productVersion">Product version of the file.</param>
    /// <param name="originalFilename">Original filename of the file.</param>
    /// <param name="publishTime">Publish time of the file.</param>
    /// <param name="language">Language of the file.</param>
    /// <param name="author">Author of the file.</param>
    /// <param name="emailAddress">Email address of the file.</param>
    /// <param name="sourceUrl">source URL of the file.</param>
    /// <param name="authenticatedAttributesFile">authenticated attributes file of the file.</param>
    public FileMetadata(
        string fileName,
        string? internalName = null,
        string? fileVersion = null,
        string? fileDescription = null,
        string? product = null,
        string? productVersion = null,
        string? originalFilename = null,
        string? publishTime = null,
        string? language = null,
        string? author = null,
        string? emailAddress = null,
        string? sourceUrl = null,
        string? authenticatedAttributesFile = null)
    {
        FileName = fileName;
        InternalName = internalName;
        FileVersion = fileVersion;
        FileDescription = fileDescription;
        Product = product;
        ProductVersion = productVersion;
        OriginalFilename = originalFilename;
        PublishTime = publishTime;
        Language = language;
        Author = author;
        EmailAddress = emailAddress;
        SourceUrl = sourceUrl;
        AuthenticatedAttributesFile = authenticatedAttributesFile;
    }

    /// <summary>
    /// Gets the hash code for the file metadata.
    /// </summary>
    /// <returns>Hashcode of this object</returns>
    public override int GetHashCode()
    {
        int hashCode = HashCode.Combine(FileName,
                                InternalName,
                                FileVersion,
                                FileDescription,
                                Product,
                                ProductVersion,
                                OriginalFilename,
                                PublishTime);

        hashCode = HashCode.Combine(hashCode, Language, Author, EmailAddress, SourceUrl, AuthenticatedAttributesFile);

        return hashCode;
    }

    /// <summary>
    /// Compares the file metadata for equality.
    /// </summary>
    /// <param name="obj">FileMetadata object to compare</param>
    /// <returns>true if equal; otherwise false</returns>
    public override bool Equals(object? obj)
    {
        return obj is FileMetadata fileMetadata &&
                fileMetadata.AuthenticatedAttributesFile == AuthenticatedAttributesFile &&
                fileMetadata.Author == Author &&
                fileMetadata.EmailAddress == EmailAddress &&
                fileMetadata.FileDescription == FileDescription &&
                fileMetadata.FileName == FileName &&
                fileMetadata.FileVersion == FileVersion &&
                fileMetadata.InternalName == InternalName &&
                fileMetadata.Language == Language &&
                fileMetadata.OriginalFilename == OriginalFilename &&
                fileMetadata.Product == Product &&
                fileMetadata.ProductVersion == ProductVersion &&
                fileMetadata.PublishTime == PublishTime &&
                fileMetadata.SourceUrl == SourceUrl;
    }
}
