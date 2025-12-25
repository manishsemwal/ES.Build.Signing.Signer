// <copyright file="RetryFileHelper.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Utilities;

using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Security;
using System.Xml.Linq;
using Polly;
using Polly.Retry;
using Directory = Microsoft.Internal.Windows.Tools.Build.Utilities.LongDirectory;
using File = Microsoft.Internal.Windows.Tools.Build.Utilities.LongFile;
using KVP = KeyValuePair<string, string?>;
using MVP = KeyValuePair<string, double>;

/// <summary>
/// Wrapper class with retry logic for File IO operations using LongFile
/// </summary>
public static class RetryFileHelper
{
    /// <summary>
    /// Gets and sets int used for RetryFileHelper retry count between retries.
    /// </summary>
    public static int RetryCount { get; set; } = 1;

    /// <summary>
    /// Gets and sets delay time in milliseconds between retries.
    /// </summary>
    public static int RetryDelayMilliseconds { get; set; } = 2000;

    private static readonly Func<Exception, bool> HandleExceptionFilter = (exception) =>
        exception is IOException or UnauthorizedAccessException or SecurityException or AccessViolationException or NotSupportedException;

    /// <summary>
    /// Writes the specified [contents] to a file at the given [filePath] with a built-in retry policy.
    /// </summary>
    /// <param name="filePath">The path of the file to write the contents to.</param>
    /// <param name="contents">The contents to be written to the file.</param>
    /// <param name="logInfo">An optional action for logging exception information and additional details during retries. Defaults to null.</param>
    /// <exception cref="ArgumentNullException">Thrown if the filePath or contents parameter is null.</exception>
    /// <remarks>
    /// The method implements a retry policy to handle standard file IO exceptions.
    /// It will retry up to RetryCount times, waiting RetryDelayMilliseconds seconds between each attempt.
    /// If the logInfo action is provided, it logs information about the exception, wait time, and retry count for each retry attempt.
    /// The method also ensures the directory exists before writing the file.
    /// </remarks>
    public static void WriteAllText(
        string filePath,
        string contents,
        Action<string, IEnumerable<KVP>?, IEnumerable<MVP>?> logInfo = null)
    {
        ArgumentNullException.ThrowIfNull(filePath);
        ArgumentNullException.ThrowIfNull(contents);

        RetryPolicy retryIfException = BuildPolicy(logInfo, [new KVP("FilePath", filePath)]);

        string? directoryPath = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(directoryPath))
        {
            CreateDirectory(directoryPath);
        }

        retryIfException.Execute(() => File.WriteAllText(filePath, contents));
    }

    /// <summary>
    /// Writes the specified [contents] to a file at the given [filePath] with a built-in retry policy.
    /// </summary>
    /// <param name="filePath">The path of the file to write the lines to.</param>
    /// <param name="contents">The list of lines to be written to the file.</param>
    /// <param name="logInfo">An optional action for logging exception information and additional details during retries. Defaults to null.</param>
    /// <exception cref="ArgumentNullException">Thrown if the filePath or contents parameter is null.</exception>
    /// <remarks>
    /// The method implements a retry policy to handle standard file IO exceptions.
    /// It will retry up to RetryCount times, waiting RetryDelayMilliseconds seconds between each attempt.
    /// If the logInfo action is provided, it logs information about the exception, wait time, and retry count for each retry attempt.
    /// The method also ensures the directory exists before writing the file.
    /// </remarks>
    public static void WriteAllLines(
        string filePath,
        List<string> contents,
        Action<string, IEnumerable<KVP>?, IEnumerable<MVP>?> logInfo = null)
    {
        ArgumentNullException.ThrowIfNull(filePath);
        ArgumentNullException.ThrowIfNull(contents);

        RetryPolicy retryIfException = BuildPolicy(logInfo, [new KVP("FilePath", filePath)]);

        string? directoryPath = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(directoryPath))
        {
            CreateDirectory(directoryPath);
        }

        retryIfException.Execute(() => File.WriteAllLines(filePath, contents));
    }

    /// <summary>
    /// Writes the [bytesContent] to a file at the given [filePath] with a built-in retry policy.
    /// </summary>
    /// <param name="filePath">The path of the file to write the lines to.</param>
    /// <param name="contents">The list of lines to be written to the file.</param>
    /// <param name="logInfo">An optional action for logging exception information and additional details during retries. Defaults to null.</param>
    /// <exception cref="ArgumentNullException">Thrown if the filePath or contents parameter is null.</exception>
    /// <remarks>
    /// The method implements a retry policy to handle standard file IO exceptions.
    /// It will retry up to RetryCount times, waiting RetryDelayMilliseconds seconds between each attempt.
    /// If the logInfo action is provided, it logs information about the exception, wait time, and retry count for each retry attempt.
    /// The method also ensures the directory exists before writing the file.
    /// </remarks>
    public static void WriteAllBytes(
        string filePath,
        byte[] bytesContent,
        Action<string, IEnumerable<KVP>?, IEnumerable<MVP>?> logInfo = null)
    {
        ArgumentNullException.ThrowIfNull(filePath);
        ArgumentNullException.ThrowIfNull(bytesContent);

        RetryPolicy retryIfException = BuildPolicy(logInfo, [new KVP("FilePath", filePath)]);

        string? directoryPath = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(directoryPath))
        {
            CreateDirectory(directoryPath);
        }

        retryIfException.Execute(() => File.WriteAllBytes(filePath, bytesContent));
    }

    /// <summary>
    /// Updates the last write time of a file at the given [filepath] with [updateTime].
    /// </summary>
    /// <param name="filePath">The path of the file to write the lines to.</param>
    /// <param name="updateTime">The last write time to update to.</param>
    /// <param name="logInfo">An optional action for logging exception information and additional details during retries. Defaults to null.</param>
    /// <exception cref="ArgumentNullException">Thrown if the filePath or contents parameter is null.</exception>
    /// <remarks>
    /// The method implements a retry policy to handle standard file IO exceptions.
    /// It will retry up to RetryCount times, waiting RetryDelayMilliseconds seconds between each attempt.
    /// If the logInfo action is provided, it logs information about the exception, wait time, and retry count for each retry attempt.
    /// The method also ensures the directory exists before writing the file.
    /// </remarks>
    public static void UpdateFileWriteTime(
        string filePath,
        DateTimeOffset updateTime,
        Action<string, IEnumerable<KVP>?, IEnumerable<MVP>?> logInfo = null)
    {
        ArgumentNullException.ThrowIfNull(filePath);

        RetryPolicy retryIfException = BuildPolicy(logInfo, [new KVP("FilePath", filePath)]);

        string? directoryPath = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(directoryPath))
        {
            CreateDirectory(directoryPath);
        }

        retryIfException.Execute(() => File.SetLastWriteTimeUtc(filePath, updateTime.UtcDateTime));
    }

    /// <summary>
    /// Checks if file exists in the given path
    /// No retry mechanism added to this logic
    /// As internal File.Exists has a try catch block defined which will return false in case of exception
    /// </summary>
    /// <param name="path">Input file path</param>
    /// <returns>returns true if exists, else false</returns>
    public static bool FileExists(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        return File.Exists(path);
    }

    /// <summary>
    /// Creates or overwrites the specified file, specifying a buffer size and a System.IO.FileOptions
    /// value that describes how to create or overwrite the file.
    /// For any given exception it will retry with the count
    /// and delay set in RetryCount and RetryDelayMilliseconds.
    /// If exception still exists, it is thrown. Non-listed exceptions are thrown without retrying
    /// </summary>
    /// <param name="filePath">Create file path</param>
    /// <param name="bufferSize"></param>
    /// <param name="fileOptions"></param>
    /// <param name="logInfo">Optional param, reference of Log.Info to log the details upon retrying</param>
    /// <returns>Returns FileStream of created file</returns>
    public static FileStream CreateFile(
        string filePath,
        Action<string, IEnumerable<KVP>?, IEnumerable<MVP>?> logInfo = null,
        int bufferSize = 4096,
        FileOptions fileOptions = FileOptions.None)
    {
        ArgumentNullException.ThrowIfNull(filePath);

        RetryPolicy retryIfException = BuildPolicy(logInfo, [new KVP("FilePath", filePath)]);

        return retryIfException.Execute(() => File.Create(filePath, bufferSize, fileOptions));
    }

    /// <summary>
    /// Reads the given input file entire content in a string
    /// For any given exception it will retry with the count
    /// and delay set in RetryCount and RetryDelayMilliseconds.
    /// If exception still exists, it is thrown. Non-listed exceptions are thrown without retrying
    /// </summary>
    /// <param name="filePath">Input file path</param>
    /// <returns></returns>
    /// <param name="logInfo">Optional param, reference of Log.Info to log the details upon retrying</param>
    /// <returns>Returns string with file content</returns>
    public static string ReadAllText(
        string filePath,
        Action<string, IEnumerable<KVP>?, IEnumerable<MVP>?>? logInfo = null)
    {
        ArgumentNullException.ThrowIfNull(filePath);

        RetryPolicy retryIfException = BuildPolicy(logInfo, [new KVP("FilePath", filePath)]);

        return retryIfException.Execute(() => File.ReadAllText(filePath));
    }

    /// <summary>
    /// Reads the given input file content in array of lines
    /// For any given exception it will retry with the count
    /// and delay set in RetryCount and RetryDelayMilliseconds.
    /// If exception still exists, it is thrown. Non-listed exceptions are thrown without retrying
    /// </summary>
    /// <param name="filePath">Input file path</param>
    /// <param name="logInfo">Optional param, reference of Log.Info to log the details upon retrying</param>
    /// <returns>Returns string[] with file content</returns>
    public static string[] ReadAllLines(
        string filePath,
        Action<string, IEnumerable<KVP>?, IEnumerable<MVP>?> logInfo = null)
    {
        ArgumentNullException.ThrowIfNull(filePath);

        RetryPolicy retryIfException = BuildPolicy(logInfo, [new KVP("FilePath", filePath)]);

        return retryIfException.Execute(() => File.ReadAllLines(filePath));
    }

    /// <summary>
    /// Reads the given path file
    /// For any given exception it will retry with the count
    /// and delay set in RetryCount and RetryDelayMilliseconds.
    /// If exception still exists, it is thrown. Non-listed exceptions are thrown without retrying
    /// </summary>
    /// <param name="filePath">Input file path</param>
    /// <param name="logInfo">Optional param, reference of Log.Info to log the details upon retrying</param>
    /// <returns>Returns IEnumerable<string> with file content</returns>
    public static List<string> ReadLines(
        string filePath,
        Action<string, IEnumerable<KVP>?, IEnumerable<MVP>?> logInfo = null)
    {
        ArgumentNullException.ThrowIfNull(filePath);

        RetryPolicy retryIfException = BuildPolicy(logInfo, [new KVP("FilePath", filePath)]);

        return retryIfException.Execute(() => File.ReadLines(filePath).ToList());
    }

    /// <summary>
    /// Reads the given path file
    /// For any given exception it will retry with the count
    /// and delay set in RetryCount and RetryDelayMilliseconds.
    /// If exception still exists, it is thrown. Non-listed exceptions are thrown without retrying
    /// </summary>
    /// <param name="filePath">Input file path</param>
    /// <param name="logInfo">Optional param, reference of Log.Info to log the details upon retrying</param>
    /// <returns>Returns a byte array with file content.</returns>
    public static byte[] ReadAllBytes(
        string filePath,
        Action<string, IEnumerable<KVP>?, IEnumerable<MVP>?> logInfo = null)
    {
        ArgumentNullException.ThrowIfNull(filePath);
        RetryPolicy retryIfException = BuildPolicy(logInfo, [new KVP("FilePath", filePath)]);

        return retryIfException.Execute(() => File.ReadAllBytes(filePath));
    }

    /// <summary>
    /// Opens the given file with Write mode, returns FileStream
    /// For any given exception it will retry with the count
    /// and delay set in RetryCount and RetryDelayMilliseconds.
    /// If exception still exists, it is thrown. Non-listed exceptions are thrown without retrying
    /// </summary>
    /// <param name="filePath">Input file path</param>
    /// <param name="logInfo">Optional param, reference of Log.Info to log the details upon retrying</param>
    /// <returns>Returns FileStream of the file</returns>
    public static FileStream OpenWrite(
        string filePath,
        Action<string, IEnumerable<KVP>?, IEnumerable<MVP>?> logInfo = null)
    {
        ArgumentNullException.ThrowIfNull(filePath);

        RetryPolicy retryIfException = BuildPolicy(logInfo, [new KVP("FilePath", filePath)]);

        return retryIfException.Execute(() => File.OpenWrite(filePath));
    }

    /// <summary>
    /// Opens the given file with Append mode, returns FileStream
    /// For any given exception it will retry with the count
    /// and delay set in RetryCount and RetryDelayMilliseconds.
    /// If exception still exists, it is thrown. Non-listed exceptions are thrown without retrying
    /// </summary>
    /// <param name="filePath">Input file path</param>
    /// <param name="logInfo">Optional param, reference of Log.Info to log the details upon retrying</param>
    /// <returns>Returns FileStream of the file</returns>
    public static FileStream OpenAppend(
        string filePath,
        Action<string, IEnumerable<KVP>?, IEnumerable<MVP>?> logInfo = null)
    {
        ArgumentNullException.ThrowIfNull(filePath);

        RetryPolicy retryIfException = BuildPolicy(logInfo, [new KVP("FilePath", filePath)]);

        return retryIfException.Execute(() => File.Open(filePath, FileMode.Append, share: FileShare.ReadWrite));
    }

    /// <summary>
    /// Opens the given input file with Read mode
    /// For any given exception it will retry with the count
    /// and delay set in RetryCount and RetryDelayMilliseconds.
    /// If exception still exists, it is thrown. Non-listed exceptions are thrown without retrying
    /// </summary>
    /// <param name="filePath">Input file path</param>
    /// <param name="logInfo">Optional param, reference of Log.Info to log the details upon retrying</param>
    /// <returns>StreamReader of the opened file</returns>
    public static StreamReader OpenText(
        string filePath,
        Action<string, IEnumerable<KVP>?, IEnumerable<MVP>?> logInfo = null)
    {
        ArgumentNullException.ThrowIfNull(filePath);

        RetryPolicy retryIfException = BuildPolicy(logInfo, [new KVP("FilePath", filePath)]);

        return retryIfException.Execute(() => File.OpenText(filePath));
    }

    /// <summary>
    /// Copies files from source to destination path
    /// For any given exception it will retry with the count
    /// and delay set in RetryCount and RetryDelayMilliseconds.
    /// If exception still exists, it is thrown. Non-listed exceptions are thrown without retrying
    /// </summary>
    /// <param name="sourcePath">Source file path</param>
    /// <param name="destinationPath">Destination file path</param>
    /// <param name="overwrite">overwrite destination file if already present</param>
    /// <param name="logInfo">Optional param, reference of Log.Info to log the details upon retrying</param>
    public static void CopyFile(
        string sourcePath,
        string destinationPath,
        bool overwrite = false,
        Action<string, IEnumerable<KVP>?, IEnumerable<MVP>?> logInfo = null)
    {
        ArgumentNullException.ThrowIfNull(sourcePath);
        ArgumentNullException.ThrowIfNull(destinationPath);

        RetryPolicy retryIfException = BuildPolicy(logInfo, [
            new KVP("SourcePath", sourcePath),
            new KVP("DestinationPath", destinationPath),
        ]);

        string? directoryPath = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrWhiteSpace(directoryPath))
        {
            CreateDirectory(directoryPath);
        }

        retryIfException.Execute(() => File.Copy(sourcePath, destinationPath, overwrite));
    }

    /// <summary>
    ///Moves files from source to destination path
    /// For any given exception it will retry with the count
    /// and delay set in RetryCount and RetryDelayMilliseconds.
    /// If exception still exists, it is thrown. Non-listed exceptions are thrown without retrying
    /// </summary>
    /// <param name="sourcePath">Source file path</param>
    /// <param name="destinationPath">Destination file path</param>
    /// <param name="logInfo">Optional param, reference of Log.Info to log the details upon retrying</param>
    public static void MoveFile(
        string sourcePath,
        string destinationPath,
        Action<string, IEnumerable<KVP>?, IEnumerable<MVP>?> logInfo = null)
    {
        ArgumentNullException.ThrowIfNull(sourcePath);
        ArgumentNullException.ThrowIfNull(destinationPath);

        RetryPolicy retryIfException = BuildPolicy(logInfo, [
            new KVP("SourcePath", sourcePath),
            new KVP("DestinationPath", destinationPath),
        ]);

        string? directoryPath = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrWhiteSpace(directoryPath))
        {
            CreateDirectory(directoryPath, logInfo);
        }

        retryIfException.Execute(() => File.Move(sourcePath, destinationPath));
    }

    /// <summary>
    /// Deletes the file in given path
    /// For any given exception it will retry with the count
    /// and delay set in RetryCount and RetryDelayMilliseconds.
    /// If exception still exists, it is thrown. Non-listed exceptions are thrown without retrying
    /// </summary>
    /// <param name="filePath">Input file path</param>
    /// <param name="logInfo">Optional param, reference of Log.Info to log the details upon retrying</param>
    public static void DeleteFile(
        string filePath,
        Action<string, IEnumerable<KVP>?, IEnumerable<MVP>?> logInfo = null)
    {
        ArgumentNullException.ThrowIfNull(filePath);

        RetryPolicy retryIfException = BuildPolicy(logInfo, [new KVP("FilePath", filePath)]);

        retryIfException.Execute(() => File.Delete(filePath));
    }

    /// <summary>
    /// Reads the FileAttributes(Hidden, encrypted, readonly,..) of the given file path
    /// For any given exception it will retry with the count
    /// and delay set in RetryCount and RetryDelayMilliseconds.
    /// If exception still exists, it is thrown. Non-listed exceptions are thrown without retrying
    /// </summary>
    /// <param name="filePath">Input file path</param>
    /// <param name="logInfo">Optional param, reference of Log.Info to log the details upon retrying</param>
    /// <returns>Returns FileAttributes of the file</returns>
    public static FileAttributes GetFileAttributes(
        string filePath,
        Action<string, IEnumerable<KVP>?, IEnumerable<MVP>?> logInfo = null)
    {
        ArgumentNullException.ThrowIfNull(filePath);

        RetryPolicy retryIfException = BuildPolicy(logInfo, [new KVP("FilePath", filePath)]);

        return retryIfException.Execute(() => File.GetAttributes(filePath));
    }

    /// <summary>
    /// Sets the FileAttributes(Hidden, encrypted, readonly,..) of the given file path
    /// For any given exception it will retry with the count
    /// and delay set in RetryCount and RetryDelayMilliseconds.
    /// If exception still exists, it is thrown. Non-listed exceptions are thrown without retrying
    /// </summary>
    /// <param name="filePath">file path</param>
    /// <param name="fileAttributes">FileAttribute enum to be set to the file</param>
    /// <param name="logInfo">Optional param, reference of Log.Info to log the details upon retrying</param>
    public static void SetFileAttributes(
        string filePath,
        FileAttributes fileAttributes,
        Action<string, IEnumerable<KVP>?, IEnumerable<MVP>?> logInfo = null)
    {
        ArgumentNullException.ThrowIfNull(filePath);

        RetryPolicy retryIfException = BuildPolicy(logInfo, [new KVP("FilePath", filePath)]);

        retryIfException.Execute(() => File.SetAttributes(filePath, fileAttributes));
    }

    /// <summary>
    /// Get a FileDetails structure from an existing file via the NT GetFileInformationByHandle
    /// operation
    /// No retry mechanism added to this logic
    /// </summary>
    /// <param name="path">Input file path</param>
    /// <returns>Returns file details like attributes, timestamp, file size, etc..,</returns>
    public static File.Details GetFileDetails(
        string filePath,
        Action<string, IEnumerable<KVP>?, IEnumerable<MVP>?> logInfo = null)
    {
        ArgumentNullException.ThrowIfNull(filePath);

        RetryPolicy retryIfException = BuildPolicy(logInfo, [new KVP("FilePath", filePath)]);

        return retryIfException.Execute(() => File.GetFileDetails(filePath));
    }

    /// <summary>
    /// Checks if a directory exists at the specified [directoryPath] with a built-in retry policy.
    /// </summary>
    /// <param name="directoryPath">The path of the directory to probe.</param>
    /// <param name="logInfo">An optional action for logging exception information during retries. Defaults to null.</param>
    /// <exception cref="ArgumentNullException">Thrown if the directoryPath parameter is null.</exception>
    /// <remarks>
    /// The method implements a retry policy to handle standard file IO exceptions.
    /// It will retry up to RetryCount times, waiting RetryDelayMilliseconds seconds between each attempt.
    /// If the logInfo action is provided, it logs information about the exception, wait time, and retry count for each retry attempt.
    /// </remarks>
    public static bool DirectoryExists(
        string directoryPath,
        Action<string, IEnumerable<KVP>?, IEnumerable<MVP>?> logInfo = null)
    {
        ArgumentNullException.ThrowIfNull(directoryPath);

        RetryPolicy retryIfException = BuildPolicy(logInfo, [new KVP("DirectoryPath", directoryPath)]);

        return retryIfException.Execute(() => Directory.Exists(directoryPath));
    }

    /// <summary>
    /// Creates a directory at the specified [directoryPath] with a built-in retry policy.
    /// </summary>
    /// <param name="directoryPath">The path of the directory to be created.</param>
    /// <param name="logInfo">An optional action for logging exception information during retries. Defaults to null.</param>
    /// <exception cref="ArgumentNullException">Thrown if the directoryPath parameter is null.</exception>
    /// <remarks>
    /// The method implements a retry policy to handle standard file IO exceptions.
    /// It will retry up to RetryCount times, waiting RetryDelayMilliseconds seconds between each attempt.
    /// If the logInfo action is provided, it logs information about the exception, wait time, and retry count for each retry attempt.
    /// </remarks>
    public static void CreateDirectory(
        string directoryPath,
        Action<string, IEnumerable<KVP>?, IEnumerable<MVP>?> logInfo = null)
    {
        ArgumentNullException.ThrowIfNull(directoryPath);

        RetryPolicy retryIfException = BuildPolicy(logInfo, [new KVP("DirectoryPath", directoryPath)]);

        retryIfException.Execute(() => Directory.CreateDirectory(directoryPath));
    }

    /// <summary>
    /// Opens an xml file at [filePath] with a built-in retry policy.
    /// </summary>
    /// <param name="filePath">The path of to the xml document.</param>
    /// <param name="logInfo">An optional action for logging exception information during retries. Defaults to null.</param>
    /// <exception cref="ArgumentNullException">Thrown if the filePath parameter is null.</exception>
    /// <remarks>
    /// The method implements a retry policy to handle standard file IO exceptions.
    /// It will retry up to RetryCount times, waiting RetryDelayMilliseconds seconds between each attempt.
    /// If the logInfo action is provided, it logs information about the exception, wait time, and retry count for each retry attempt.
    /// </remarks>
    public static XDocument LoadXDocument(
        string filePath,
        Action<string, IEnumerable<KVP>?, IEnumerable<MVP>?> logInfo = null)
    {
        ArgumentNullException.ThrowIfNull(filePath);

        RetryPolicy retryIfException = BuildPolicy(logInfo, [new KVP("FilePath", filePath)]);

        return retryIfException.Execute(() => XDocument.Load(filePath));
    }

    private static RetryPolicy BuildPolicy(Action<string, IEnumerable<KVP>?, IEnumerable<MVP>?>? logInfo, KVP[] context, [CallerMemberName] string? methodName = null)
    {
        return Policy
            .Handle(HandleExceptionFilter)
            .WaitAndRetry(
                RetryCount,
                _ => TimeSpan.FromMilliseconds(RetryDelayMilliseconds),
                onRetry: BuildOnRetryCallback(logInfo, context, methodName)
            );
    }

    private static Action<Exception, TimeSpan, int, Context> BuildOnRetryCallback(Action<string, IEnumerable<KVP>?, IEnumerable<MVP>?>? logInfo, KVP[] context, [CallerMemberName] string? methodName = null)
    {
        return (ex, waitTime, count, Context) =>
        {
            logInfo?.Invoke($"Exception occurred in {nameof(RetryFileHelper)}.{methodName}",
                context.Concat(
                [
                    new KVP("ExceptionType", ex.GetType().ToString()),
                    new KVP("WaitTimeBeforeRetry", waitTime.TotalMilliseconds.ToString()),
                    new KVP("RetryCount", count.ToString()),
                ]).ToArray(), null);
        };
    }
}