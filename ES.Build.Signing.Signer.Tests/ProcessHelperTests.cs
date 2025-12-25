// <copyright file="ProcessHelperTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using System;
using System.Linq;
using System.Runtime.InteropServices;
using ES.Build.Signing.Library;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public class ProcessHelperTests
{
    [TestMethod]
    public void Execute_Succeeds_CapturesOutput()
    {
        ProcessHelper helper = new();
        ProcessHelperResult result = helper.Execute("cmd.exe", "/c echo hello_world");
        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(0, result.ReturnCode);
        Assert.IsTrue(result.OutputStandardLines.Any(l => l.Equals("hello_world", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public void Execute_SaveStandardOutputFalse_DoesNotCapture()
    {
        ProcessHelper helper = new();
        ProcessHelperResult result = helper.Execute(TimeSpan.FromSeconds(5), "cmd.exe", "/c echo hidden_output", traceMethod: null, saveStandardOutput: false, logTimeoutAsError: true);
        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(0, result.ReturnCode);
        Assert.AreEqual(0, result.OutputStandardLines.Count);
        Assert.AreEqual(0, result.AllStandardOutputLines.Count);
    }

    [TestMethod]
    public void Execute_NonExistentExecutable_ReturnsErrorCode()
    {
        ProcessHelper helper = new();
        string command = $"nonexistent_executable_12345_{Guid.NewGuid()}.exe";
        ProcessHelperResult result = helper.Execute(command, null);
        Assert.IsFalse(result.Succeeded);
        Assert.AreNotEqual(0, result.ReturnCode);
        Assert.AreEqual(command, result.ExecutablePath);
    }

    [TestMethod]
    public void Execute_Timeout_KillsProcess()
    {
        ProcessHelper helper = new();
        ProcessHelperResult result = helper.Execute(TimeSpan.FromMilliseconds(500), "cmd.exe", "/c ping -n 6 127.0.0.1 >nul");
        Assert.IsFalse(result.Succeeded);
        Assert.AreNotEqual(0, result.ReturnCode);
    }

    [TestMethod]
    public void Execute_ShortTimeout_IsHonored_NoTrace()
    {
        // Command would take >1s (ping -n 2) but we only allow 200ms.
        ProcessHelper helper = new();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        ProcessHelperResult result = helper.Execute(TimeSpan.FromMilliseconds(200), "cmd.exe", "/c ping -n 2 127.0.0.1 >nul");
        sw.Stop();
        Assert.IsFalse(result.Succeeded, "Process should not succeed when forcibly timed out.");
        Assert.AreNotEqual(0, result.ReturnCode, "Non-zero exit code expected on timeout.");
        // Elapsed should be significantly less than expected full run (>1000ms)
        Assert.IsTrue(sw.ElapsedMilliseconds < 1000, $"Timeout not honored; elapsed {sw.ElapsedMilliseconds}ms");
    }

    [TestMethod]
    public void Execute_ShortTimeout_IsHonored_WithTrace()
    {
        ProcessHelper helper = new();
        string? traced = null;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        ProcessHelperResult result = helper.Execute(TimeSpan.FromMilliseconds(250), "cmd.exe", "/c ping -n 2 127.0.0.1 >nul", c => traced = c);
        sw.Stop();
        Assert.IsFalse(result.Succeeded, "Process should time out.");
        Assert.IsNotNull(traced, "Trace callback should have been invoked.");
        Assert.IsTrue(traced!.Contains("ping -n 2"));
        Assert.AreNotEqual(0, result.ReturnCode);
        Assert.IsTrue(sw.ElapsedMilliseconds < 1200, $"Timeout not honored; elapsed {sw.ElapsedMilliseconds}ms");
    }

    [TestMethod]
    public void Execute_LongTimeout_AllowsCompletion_NoTrace()
    {
        // Allow enough time for a short ping to complete.
        ProcessHelper helper = new();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        ProcessHelperResult result = helper.Execute(TimeSpan.FromSeconds(5), "cmd.exe", "/c ping -n 2 127.0.0.1 >nul");
        sw.Stop();
        Assert.IsTrue(result.Succeeded, "Process should complete successfully within timeout.");
        Assert.AreEqual(0, result.ReturnCode);
        Assert.IsTrue(sw.ElapsedMilliseconds >= 900, "Process finished too quickly; may not have executed expected delay.");
    }

    [TestMethod]
    public void Execute_LongTimeout_AllowsCompletion_WithTrace()
    {
        ProcessHelper helper = new();
        string? traced = null;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        ProcessHelperResult result = helper.Execute(TimeSpan.FromSeconds(4), "cmd.exe", "/c ping -n 2 127.0.0.1 >nul", c => traced = c);
        sw.Stop();
        Assert.IsTrue(result.Succeeded);
        Assert.AreEqual(0, result.ReturnCode);
        Assert.IsNotNull(traced);
        Assert.IsTrue(traced!.Contains("ping -n 2"));
        Assert.IsTrue(sw.ElapsedMilliseconds >= 900, "Process finished too quickly; may not have executed expected delay.");
    }

    [TestMethod]
    public void Execute_TimeSpanZero_Throws()
    {
        ProcessHelper helper = new();
        Assert.ThrowsException<ArgumentException>(() => helper.Execute(TimeSpan.Zero, "cmd.exe", "/c echo fail"));
    }

    [TestMethod]
    public void Execute_TraceMethod_CalledWithFullCommand()
    {
        string? traced = null;
        ProcessHelper helper = new();
        ProcessHelperResult result = helper.Execute(TimeSpan.FromSeconds(2), "cmd.exe", "/c echo trace_me", c => traced = c);
        Assert.IsTrue(result.Succeeded);
        Assert.IsNotNull(traced);
        Assert.IsTrue(traced!.Contains("cmd.exe") && traced.Contains("echo trace_me"));
    }
}
