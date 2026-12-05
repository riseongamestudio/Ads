using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;
using UnityEngine;

namespace RiseOn.Ads.Tests {
    [Serializable] internal sealed class NativeCase {
        public string Id;
        [JsonProperty("expected")] public bool? Expected;
        public NativeLayoutInput Input;
    }
    [Serializable] internal sealed class NativeCases { public NativeCase[] Cases; }
    [Serializable] internal sealed class NativeGolden {
        public string Id;
        public NativeLayoutResult Output;
        public string Error;
    }
    [Serializable] internal sealed class NativeGoldens {
        public int SchemaVersion = 1;
        public string EngineSha256;
        public NativeGolden[] Cases;
    }

    public sealed class NativeLayoutGoldenTests {
        private static readonly FixedNativeTextMeasure measure = new();
        private static readonly JsonSerializerSettings json = new() { ContractResolver = new FieldResolver() };

        private sealed class FieldResolver : DefaultContractResolver {
            protected override List<MemberInfo> GetSerializableMembers(Type type) => new(type.GetFields(BindingFlags.Public | BindingFlags.Instance));
        }
        private static string DataDirectory {
            get {
                var package = PackageInfo.FindForAssembly(typeof(NativeLayout).Assembly);
                string root = package != null ? package.resolvedPath : Path.Combine(Application.dataPath, "Core");
                return Path.Combine(root, "Tests", "NativeLayout");
            }
        }

        private static IEnumerable<TestCaseData> Matrix() {
            var inputs = JsonConvert.DeserializeObject<NativeCases>(File.ReadAllText(Path.Combine(DataDirectory, "cases.json")));
            var golden = JsonConvert.DeserializeObject<NativeGoldens>(File.ReadAllText(Path.Combine(DataDirectory, "golden.json")));
            Assert.That(golden.Cases.Length, Is.EqualTo(inputs.Cases.Length));
            var seen = new HashSet<string>();
            for (int i = 0; i < inputs.Cases.Length; i++) {
                var item = inputs.Cases[i];
                Assert.That(seen.Add(item.Id), Is.True, "Duplicate case " + item.Id);
                Assert.That(golden.Cases[i].Id, Is.EqualTo(item.Id));
                yield return new TestCaseData(item, golden.Cases[i]).SetName(item.Id);
            }
        }

        [Test] public void GoldenIdentifiesTheReferenceSource() {
            var golden = JsonConvert.DeserializeObject<NativeGoldens>(File.ReadAllText(Path.Combine(DataDirectory, "golden.json")));
            Assert.That(golden.SchemaVersion, Is.EqualTo(1));
            using (var sha = System.Security.Cryptography.SHA256.Create()) {
                string actual = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(Path.Combine(DataDirectory, "../../Runtime/NativeLayout/NativeLayout.cs")))).Replace("-", "").ToLowerInvariant();
                Assert.That(golden.EngineSha256, Is.EqualTo(actual));
            }
        }

        [TestCaseSource(nameof(Matrix))]
        public void MatchesGolden(object inputCase, object goldenCase) {
            var item = (NativeCase)inputCase;
            var expected = (NativeGolden)goldenCase;
            var actual = Evaluate(item);
            Assert.That(item.Input, Is.Not.Null, item.Id + " input deserialization");
            Assert.That(actual.Error, Is.Empty, item.Id + " unexpected reference exception");
            Assert.That(actual.Error, Is.EqualTo(expected.Error), item.Id);
            Compare(expected.Output, actual.Output, item.Id);
        }

        private static IEnumerable<TestCaseData> ExpectedRejections() {
            var inputs = JsonConvert.DeserializeObject<NativeCases>(File.ReadAllText(Path.Combine(DataDirectory, "cases.json")));
            foreach (var item in inputs.Cases)
                if (item.Expected.HasValue)
                    yield return new TestCaseData(item).SetName(item.Id + "-expectation");
        }

        [TestCaseSource(nameof(ExpectedRejections))]
        public void MatchesDeclaredRenderability(object inputCase) {
            var item = (NativeCase)inputCase;
            var actual = Evaluate(item);
            Assert.That(actual.Error, Is.Empty, item.Id + " unexpected reference exception");
            Assert.That(actual.Output.Renderable, Is.EqualTo(item.Expected.Value), item.Id + " declared renderability");
        }

        // A sharp creative is always whole: none of its corners falls outside the frame's rounding.
        [Test] public void CreativeCornersStayInsideTheFrameRounding() {
            var inputs = JsonConvert.DeserializeObject<NativeCases>(File.ReadAllText(Path.Combine(DataDirectory, "cases.json")));
            var clipped = new List<string>();
            foreach (var item in inputs.Cases) {
                var result = Evaluate(item).Output;
                if (result == null || !result.Renderable || !result.HasMedia || result.Radius <= 0) continue;
                var f = result.Frame; var c = result.Creative; double r = result.Radius;
                foreach (var (x, y) in new[] { (c.X, c.Y), (c.Right, c.Y), (c.X, c.Bottom), (c.Right, c.Bottom) }) {
                    double dx = Math.Min(x - f.X, f.Right - x), dy = Math.Min(y - f.Y, f.Bottom - y);
                    if (dx < r && dy < r && (r - dx) * (r - dx) + (r - dy) * (r - dy) > r * r + .001) { clipped.Add(item.Id); break; }
                }
            }
            Assert.That(clipped, Is.Empty);
        }

        [Test] public void NullInputThrowsArgumentNullException() {
            var exception = Assert.Throws<ArgumentNullException>(() => NativeLayout.Layout(null, measure));
            Assert.That(exception.ParamName, Is.EqualTo("input"));
        }

        [Test] public void NullMeasureThrowsArgumentNullException() {
            var exception = Assert.Throws<ArgumentNullException>(() => NativeLayout.Layout(new NativeLayoutInput(), null));
            Assert.That(exception.ParamName, Is.EqualTo("measure"));
        }

        private static IEnumerable<TestCaseData> InvalidNumbers() {
            foreach (string field in new[] { "Width", "Height", "InsetLeft", "InsetTop", "InsetRight", "InsetBottom", "MediaAspect", "IconAspect", "ReturnWidth" }) {
                foreach (double value in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, -1d })
                    yield return new TestCaseData(field, value).SetName("Invalid-" + field + "-" + value.ToString(System.Globalization.CultureInfo.InvariantCulture));
                if (field == "Width" || field == "Height")
                    yield return new TestCaseData(field, 0d).SetName("Invalid-" + field + "-zero");
            }
        }

        [TestCaseSource(nameof(InvalidNumbers))]
        public void InvalidNumberRejectsWithoutGeometry(string field, double value) {
            var input = new NativeLayoutInput {
                Form = NativeForm.AppOpen, Width = 411, Height = 914,
                InsetLeft = 6, InsetTop = 52, InsetRight = 6, InsetBottom = 6,
                MediaAspect = 1.91, IconAspect = 1, ReturnWidth = 180,
                Headline = "Discover new adventures with Google Play", Action = "Install"
            };
            Assert.That(NativeLayout.Layout(input, measure).Renderable, Is.True, "Valid baseline must render");
            typeof(NativeLayoutInput).GetField(field).SetValue(input, value);
            var result = NativeLayout.Layout(input, measure);
            Assert.That(result.Renderable, Is.False, field);
            Assert.That(result.Reason, Is.EqualTo("invalid-input"), field);
            Compare(new NativeLayoutResult { Reason = "invalid-input" }, result, field);
        }

        private static void Compare(object expected, object actual, string path) {
            if (expected == null || actual == null) { Assert.That(actual, Is.EqualTo(expected), path); return; }
            var type = expected.GetType();
            if (type == typeof(double)) {
                double value = (double)actual;
                Assert.That(double.IsNaN(value) || double.IsInfinity(value), Is.False, path);
                Assert.That(value, Is.EqualTo((double)expected).Within(.01), path);
            } else if (type.IsPrimitive || type.IsEnum || type == typeof(string)) Assert.That(actual, Is.EqualTo(expected), path);
            else foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
                Compare(field.GetValue(expected), field.GetValue(actual), path + "." + field.Name);
        }

        private static NativeGolden Evaluate(NativeCase item) {
            var value = new NativeGolden { Id = item.Id, Error = "" };
            try { value.Output = NativeLayout.Layout(item.Input, measure); }
            catch (Exception exception) { value.Error = exception.GetType().Name + ": " + exception.Message; }
            return value;
        }

        /// <summary>Explicit batch entry point. Never invoked by a test; golden updates require a separate command.</summary>
        public static void GenerateGolden() {
            var inputs = JsonConvert.DeserializeObject<NativeCases>(File.ReadAllText(Path.Combine(DataDirectory, "cases.json")));
            var output = new NativeGoldens { Cases = Array.ConvertAll(inputs.Cases, Evaluate) };
            using (var sha = System.Security.Cryptography.SHA256.Create())
                output.EngineSha256 = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(Path.Combine(DataDirectory, "../../Runtime/NativeLayout/NativeLayout.cs")))).Replace("-", "").ToLowerInvariant();
            string destination = Environment.GetEnvironmentVariable("NATIVE_LAYOUT_GOLDEN") ?? Path.Combine(DataDirectory, "golden.json");
            File.WriteAllText(destination, JsonConvert.SerializeObject(output, Formatting.Indented, json));
            Debug.Log("NATIVE_LAYOUT_GOLDEN " + inputs.Cases.Length + " cases -> " + destination);
        }

        [TestCase("", 55, 0, 0, 0)]
        [TestCase("ab cd ef", 55, 0, 1, 13)]
        [TestCase("ab cd ef", 27.5, 0, 2, 26)]
        [TestCase("ab cd ef", 27.5, 1, 2, 13)]
        [TestCase("abcdefghijk", 22, 0, 3, 39)]
        [TestCase("abcdefghijk", 22, 2, 3, 26)]
        [TestCase("abcd ef", 22, 0, 2, 26)]
        [TestCase("a b", 5.5, 0, 2, 26)]
        [TestCase("a\nb", 55, 0, 2, 26)]
        [TestCase("ab", 0, 0, 0, 0)]
        [TestCase("ab", 1, 0, 2, 26)]
        public void FixedMeasureKeepsWholeLines(string text, double width, int maximum, int total, double height) {
            Assert.That(measure.Height(NativeTextRole.Body, 10, text, width, maximum, out int lines), Is.EqualTo(height).Within(1e-9));
            Assert.That(lines, Is.EqualTo(total));
        }

        [Test] public void WidthUsesCharacterAdvanceForEveryRole() {
            foreach (NativeTextRole role in Enum.GetValues(typeof(NativeTextRole)))
                Assert.That(measure.Width(role, 20, "ab cd"), Is.EqualTo(55).Within(1e-9));
        }
    }
}