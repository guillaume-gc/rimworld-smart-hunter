using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using SmartHunter.Logic;
using Xunit;

namespace SmartHunter.Tests;

// The defs refer to classes and textures by name: a mistake there builds without any error, and only shows in game. The
// project file copies the defs, the textures and the mod's sources next to the tests.
public partial class DefTests
{
    private static readonly List<XElement> Defs = Files("Defs", "*.xml")
        .SelectMany(file => XDocument.Load(file).Root!.Elements())
        .ToList();

    private static readonly string Sources = string.Concat(Files("ModSources", "*.cs").Select(File.ReadAllText));

    [Fact]
    public void Textures_Exist()
    {
        List<string> paths = Defs.SelectMany(def => def.Descendants("texPath")).Select(path => path.Value).ToList();
        Assert.NotEmpty(paths);
        Assert.All(paths, path => Assert.True(
            File.Exists(Path.Combine(AppContext.BaseDirectory, "Textures", path + ".png")), $"{path} is missing."));
    }

    [Fact]
    public void Classes_Exist()
    {
        List<string> names = Defs.DescendantsAndSelf()
            .Where(element => !element.HasElements && element.Value.StartsWith("SmartHunter.", StringComparison.Ordinal))
            .Select(element => element.Value["SmartHunter.".Length..])
            .ToList();
        Assert.NotEmpty(names);
        Assert.All(names, name => Assert.Matches($@"\bclass {name}\b", Sources));
    }

    [Fact]
    public void DefsUsedByTheCode_AreTheDefsOfTheMod()
    {
        IEnumerable<string> usedByTheCode = DefField().Matches(Sources).Select(match => match.Groups[1].Value);
        Assert.Equal(Defs.Select(def => def.Element("defName")!.Value).Order(), usedByTheCode.Order());
    }

    // The circle that the player sees.
    [Fact]
    public void SlaughterSpot_ShowsTheBlastRadius()
    {
        string radius = Defs.Descendants("specialDisplayRadius").Single().Value;
        Assert.Equal(SlaughterSpotDecision.BlastRadius, float.Parse(radius, CultureInfo.InvariantCulture));
    }

    private static string[] Files(string folder, string pattern) =>
        Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, folder), pattern, SearchOption.AllDirectories);

    [GeneratedRegex(@"public static \w+Def (SmartHunter_\w+);")]
    private static partial Regex DefField();
}
