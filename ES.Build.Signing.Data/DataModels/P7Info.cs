// <copyright file="P7Info.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>

namespace ES.Build.Signing.Data.DataModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

[Serializable]
public class P7Info
{
    public required P7ContentEmbedding P7ce { get; set; }
    public required string P7Eku { get; set; }
}
