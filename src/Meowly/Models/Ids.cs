using System;

namespace Meowly.Models;

public static class Ids
{
    public static string NewId(string prefix) => prefix + "-" + Guid.NewGuid().ToString("N")[..8];
}
