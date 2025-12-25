// <copyright file="PipelineTestClassAttribute.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.TestExtensions;

using Microsoft.VisualStudio.TestTools.UnitTesting;

public class PipelineTestClassAttribute : TestClassAttribute
{
    public override TestMethodAttribute GetTestMethodAttribute(TestMethodAttribute testMethodAttribute)
    {
        return base.GetTestMethodAttribute(
            new PipelineTestMethodAttribute(testMethodAttribute.DisplayName));
    }
}
