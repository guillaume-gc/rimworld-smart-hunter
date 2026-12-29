using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;

namespace SmartHunter.Tests;

// The game shows the name of a text that is missing, or its English version, without any error. The project file copies
// the languages and the mod's sources next to the tests.
public partial class TranslationTests
{
    private const string ReferenceLanguage = "English";

    private static readonly string LanguagesFolder = Path.Combine(AppContext.BaseDirectory, "Languages");
    private static readonly string DefsFolder = Path.Combine(AppContext.BaseDirectory, "Defs");
    private static readonly string SourcesFolder = Path.Combine(AppContext.BaseDirectory, "ModSources");

    public static TheoryData<string> OtherLanguages =>
        new(Directory.GetDirectories(LanguagesFolder)
            .Select(folder => Path.GetFileName(folder)!)
            .Where(language => language != ReferenceLanguage));

    [Fact]
    public void EveryTextUsedByTheCode_Exists()
    {
        Assert.Empty(KeysUsedByTheCode().Except(Texts(ReferenceLanguage).Keys));
    }

    [Fact]
    public void EveryText_IsUsedByTheCode()
    {
        Assert.Empty(Texts(ReferenceLanguage).Keys.Except(KeysUsedByTheCode()));
    }

    [Theory]
    [MemberData(nameof(OtherLanguages))]
    public void EveryLanguage_HasTheSameTexts(string language)
    {
        Assert.Equal(Texts(ReferenceLanguage).Keys.Order(), Texts(language).Keys.Order());
    }

    [Theory]
    [MemberData(nameof(OtherLanguages))]
    public void EveryLanguage_UsesTheSameParameters(string language)
    {
        Dictionary<string, string> translations = Texts(language);
        foreach ((string key, string text) in Texts(ReferenceLanguage))
        {
            Assert.True(Parameters(text).SetEquals(Parameters(translations[key])), $"{key} uses other parameters.");
        }
    }

    // The English texts of the defs are in the defs themselves.
    [Theory]
    [MemberData(nameof(OtherLanguages))]
    public void EveryLanguage_TranslatesTheDefs(string language)
    {
        string[] textFields = ["label", "description", "reportString"];
        Dictionary<string, string> texts = Elements(DefsFolder)
            .SelectMany(def => def.Elements().Where(field => textFields.Contains(field.Name.LocalName))
                .Select(field => (Key: $"{def.Name}/{def.Element("defName")!.Value}.{field.Name}", field.Value)))
            .ToDictionary(text => text.Key, text => text.Value);

        // Fails when a text is translated twice.
        string folder = Path.Combine(LanguagesFolder, language, "DefInjected");
        Dictionary<string, string> translations = Directory.GetDirectories(folder)
            .SelectMany(defType => Elements(defType)
                .Select(text => (Key: $"{Path.GetFileName(defType)}/{text.Name}", text.Value)))
            .ToDictionary(text => text.Key, text => text.Value);

        Assert.NotEmpty(texts);
        Assert.Equal(texts.Keys.Order(), translations.Keys.Order());
        foreach ((string key, string text) in texts)
        {
            Assert.False(string.IsNullOrWhiteSpace(translations[key]), $"{key} is empty in {language}.");
            Assert.True(JobTargets(text).SetEquals(JobTargets(translations[key])), $"{key} uses other targets.");
        }
    }

    private static IEnumerable<XElement> Elements(string folder) =>
        Directory.GetFiles(folder, "*.xml", SearchOption.AllDirectories)
            .SelectMany(file => XDocument.Load(file).Root!.Elements());

    private static HashSet<string> KeysUsedByTheCode() =>
        Directory.GetFiles(SourcesFolder, "*.cs", SearchOption.AllDirectories)
            .SelectMany(file => KeyInCode().Matches(File.ReadAllText(file)))
            .Select(match => match.Groups[1].Value)
            .ToHashSet();

    // Fails when a text is defined twice, or is empty.
    private static Dictionary<string, string> Texts(string language)
    {
        var texts = new Dictionary<string, string>();
        foreach (string file in Directory.GetFiles(Path.Combine(LanguagesFolder, language, "Keyed"), "*.xml", SearchOption.AllDirectories))
        {
            foreach (XElement text in XDocument.Load(file).Root!.Elements())
            {
                Assert.False(string.IsNullOrWhiteSpace(text.Value), $"{text.Name} is empty in {language}.");
                Assert.True(texts.TryAdd(text.Name.LocalName, text.Value), $"{text.Name} is defined twice in {language}.");
            }
        }

        Assert.NotEmpty(texts);
        return texts;
    }

    private static HashSet<string> Parameters(string text) =>
        Parameter().Matches(text).Select(match => match.Value).ToHashSet();

    private static HashSet<string> JobTargets(string text) =>
        JobTarget().Matches(text).Select(match => match.Value).ToHashSet();

    [GeneratedRegex("""
                    "(SmartHunter\.[A-Za-z.]+)"
                    """)]
    private static partial Regex KeyInCode();

    [GeneratedRegex(@"\{\d+\}")]
    private static partial Regex Parameter();

    // What a job acts on, which the game replaces with its name.
    [GeneratedRegex("Target[ABC]")]
    private static partial Regex JobTarget();
}
