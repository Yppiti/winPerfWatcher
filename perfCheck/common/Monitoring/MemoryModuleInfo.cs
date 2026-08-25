using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.Win32;
using perfCheck.Common.Compute;

namespace perfCheck.Common.Monitoring
{
    internal sealed class MemoryModuleInfo
    {
        internal string Bank;
        internal string Capacity;
        internal string Speed;
        internal string Manufacturer;
    }
}
