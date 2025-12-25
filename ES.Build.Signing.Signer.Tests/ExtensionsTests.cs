// <copyright file="ExtensionsTests.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Signer.Tests;

using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public class ExtensionsTests : TestBase
{
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public void ByteArray_ToStringWithoutDashes_ThrowsOnNull()
    {
        string hash = ((byte[])null).ToStringWithoutDashes();
    }

    [TestMethod]
    public void ByteArray_ToStringWithoutDashes_GetsCorrectValue()
    {
        byte[] bytes = Encoding.ASCII.GetBytes("hello");
        string hash = bytes.ToStringWithoutDashes();
        string expected = BitConverter.ToString(bytes).Replace("-", "");

        Assert.AreEqual(expected, hash);
    }
}
