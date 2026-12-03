#if DEVELOPMENT_TOOLS_RUNTIME_ODIN_INSPECTOR
using System;
using DevelopmentEssentials.Extensions.CS;
using DevelopmentEssentials.Extensions.Unity;
using DevelopmentEssentials.Extensions.Unity.ExtendedLogger;
#if UNITY_EDITOR
using UnityEditor;
#endif
#if UNITY_EDITOR && !SIMULATE_BUILD && ENABLE_LOGS
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using JetBrains.Annotations;
using UnityEngine;
using Color = System.Drawing.Color;
using Object = UnityEngine.Object;
#endif

namespace DevelopmentTools {

    [Serializable]
    public sealed class DebugEntry {
#if UNITY_EDITOR && !SIMULATE_BUILD && ENABLE_LOGS
        [SerializeField] [HideInInspector] public bool IsEvent;
        [SerializeField] [HideInInspector] public bool Received;
        [SerializeField] [HideInInspector] public bool IsError;

        public bool IsSeparator;

        [HideInInspector]
        public UnityEngine.Color color;

        public string   DisplayedCallerSignature;
        public string   DisplayedTime;
        public TimeSpan timestamp;

        public string DisplayedDetails;

        public List<Texture2D>                          Icons   = new();
        public List<(string details, string timestamp)> Details = new();

        public string DisplayedStackTrace;

        public StackFrame[] stackFrames;

        [SerializeField] [HideInInspector] public bool   showStackTrace = true;
        [SerializeField] [HideInInspector] public string filePath;
        [SerializeField] [HideInInspector] public int    lineNumber;
        [SerializeField] [HideInInspector] public int    columnNumber;
        [SerializeField] [HideInInspector] public string returnValue;

        private Func<string, string> returnValueFormatting;

        public Guid guid;

        public static DebugEntry Separator() => new() { IsSeparator = true };

        /// <param name="_">prevents unity from calling this during serialization (it calls parameterless ctor)</param>
        private DebugEntry(byte _ = 0) => timestamp = TimeSpan.FromSeconds(Time.realtimeSinceStartup);

        public DebugEntry(Guid guid, bool isQuantum, UnityEngine.Color color, [CanBeNull] StackTrace stackTrace, [CanBeNull] object[] parametersValues, bool isEvent, bool received, bool isError, [CanBeNull] object[] details) : this() {
#if UNITY_EDITOR
            try { // TODO parametersValues as details if method takes no parameters
                this.guid   = guid;
                this.color  = color;
                stackFrames = (stackTrace ??= new(3, true)).GetFrames() ?? Array.Empty<StackFrame>();

                if (stackFrames.Length == 0)
                    stackFrames = new StackTrace(true).GetFrames() ?? Array.Empty<StackFrame>();

                StackFrame frame = stackFrames.FirstOrDefault();

                filePath     = frame.GetFileName();
                lineNumber   = frame.GetFileLineNumber();
                columnNumber = frame.GetFileColumnNumber();

                DisplayedCallerSignature = GetSignature(frame, parametersValues,
                    className => className.Colored(Color.Gray),
                    methodName => methodName.Colored(Color.White).Size(13),
                    suffix => suffix.Colored(Color.DimGray).Size(10),
                    paramName => paramName.Colored(Color.DimGray),
                    paramValue => paramValue.Colored(Color.DarkGray),
                    paramMissingValue => paramMissingValue.Colored(Color.Orange),
                    line => line.Colored(Color.DimGray),
                    returnValue => returnValue.Colored(Color.White));

                if (isQuantum)
                    DisplayedCallerSignature = "[Q] ".Colored(Color.Cyan) + DisplayedCallerSignature;

                DisplayedStackTrace = stackFrames
                    .Select(f => f.GetFileName()?
                                     .StartAt("Assets", false, "...")
                                     .StartAt("quantum.code", true, "...")
                                     .Replace('\\', '/')
                                     .Regex(@"([^/]*)(\.cs)$", "$1".Bold().Size(13).Colored(color.AlterEditorOnlyForNow()))
                                 + (":" + f.GetFileLineNumber()).Colored(Color.Gray))
                    .Where(path => path.StartsWith("...")
                                   && !path.Contains("Core\\Core.cs"))
                    .JoinSmart("\n")
                    .Colored(color.AlterEditorOnlyForNow(.2f));

                IsEvent  = isEvent;
                Received = received;
                IsError  = isError;

                DisplayedTime = $"{(int) timestamp.TotalMinutes:D2}m {timestamp.Seconds:D2}s {timestamp.Milliseconds:D3}".Size(10).Colored(Color.White);

                DisplayedDetails = details?.JoinSmart("\n", string.Empty).Colored(Color.White);

                InfoContainer.ExtractAndModifyInfo(typeof(DebugEntry), ref DisplayedCallerSignature, ref Icons);
                InfoContainer.ExtractAndModifyInfo(typeof(DebugEntry), ref DisplayedDetails, ref Icons);

                if (isError)
                    if (DisplayedDetails.IsNullOrWhiteSpace())
                        $"{DisplayedCallerSignature}\n{stackTrace}".LogErr();
                    else
                        $"{DisplayedDetails}\n{DisplayedCallerSignature}\n{stackTrace}".LogErr();
            }
            catch (Exception e) {
#if ENABLE_LOGS
                $"Failed to create new debug entry:\n{e}".LogException();
#endif
                throw;
            }
#endif
        }

        public void AddIcons(params Texture2D[] textures) {
            if (textures != null)
                Icons.AddRange(textures.Where(t => t));
        }

        public void AddDetails([NotNull] string details) {
            TimeSpan delay          = TimeSpan.FromSeconds(Time.realtimeSinceStartupAsDouble) - timestamp;
            string   displayedDelay = $"+{delay:ss}s {delay.Milliseconds:000}";

            InfoContainer.ExtractAndModifyInfo(typeof(DebugEntry), ref details, ref Icons);

            for (int i = 0; i < Details.Count; i++)
                if (Details[i].details.IsNullOrEmpty()) {
                    Details[i] = (details, displayedDelay);
                    return;
                }

            Details.Add((details, displayedDelay)); // no empty slot to reuse
        }

        /// Will apply colors only if <paramref name="parametersValues"/> is not null
        private string GetSignature(StackFrame frame, [CanBeNull] object[] parametersValues,
            Func<string, string> classNameFormatting,
            Func<string, string> methodNameFormatting,
            Func<string, string> suffixFormatting,
            Func<string, string> paramLabelFormatting,
            Func<string, string> paramValueFormatting,
            Func<string, string> paramMissingValueFormatting,
            Func<string, string> lineNumberFormatting,
            Func<string, string> returnValueFormatting) {
            classNameFormatting         ??= x => x;
            methodNameFormatting        ??= x => x;
            suffixFormatting            ??= x => x;
            paramLabelFormatting        ??= x => x;
            paramValueFormatting        ??= x => x;
            paramMissingValueFormatting ??= x => x;
            lineNumberFormatting        ??= x => x;
            this.returnValueFormatting  =   returnValueFormatting ?? (x => x);

            (string className, string methodName, string suffix) = DebugLogger.GetHumanReadableCaller(frame);
            MethodBase method     = frame?.GetMethod();
            MethodInfo methodInfo = method as MethodInfo;
            Type       classType  = method?.DeclaringType;

            if (method != null && method.TryGet(out ColoredLogsAttribute methodAttribute))
                methodNameFormatting += name => name.Colored(methodAttribute.Color);

            if (classType != null && classType.TryGet(out ColoredLogsAttribute classAttribute))
                classNameFormatting += name => name.Colored(classAttribute.Color);

            string callerClassName  = classNameFormatting($"{CleanUp(className)}.");
            string callerMethodName = methodNameFormatting($"{CleanUp(methodName)}()");
            string callerSuffix     = suffix.IsNullOrWhiteSpace() ? string.Empty : suffixFormatting($"[{suffix}]");
            string callerLineNumber = lineNumberFormatting($":{frame?.GetFileLineNumber() ?? 0}");

            string returnTypeName  = methodInfo?.ReturnType.Name;
            string returnTypeValue = returnTypeName is null or "Void" ? string.Empty : $"\n{paramLabelFormatting("returned:")} {paramValueFormatting(CleanUp(returnTypeName))}";

            if (parametersValues == null)
                return $"{callerClassName}{callerMethodName}{callerSuffix}{callerLineNumber}{returnTypeValue}";

            ParameterInfo[] parametersInfo       = method?.GetParameters() ?? Array.Empty<ParameterInfo>();
            string          parametersWithValues = string.Empty;

            if (parametersInfo.Length > 0)
                for (int i = 0; i < parametersInfo.Length; i++) {
                    string paramName  = parametersInfo[i].Name;
                    string paramValue = i < parametersValues.Length ? parametersValues[i].SafeString("null") : paramMissingValueFormatting("???");
                    parametersWithValues += $"\n{paramLabelFormatting($"{paramLabelFormatting(paramName)}: {paramValueFormatting(CleanUp(paramValue))}")}";
                }
            else if (parametersValues.Length > 0 && parametersValues[0] != null)
                foreach (object passedParams in parametersValues)
                    parametersWithValues += $"\n{paramLabelFormatting($"{paramLabelFormatting("???")}: {paramValueFormatting(CleanUp(passedParams.SafeString("null")))}")}";

            return $"{callerClassName}{callerMethodName}{callerSuffix}{callerLineNumber}{parametersWithValues}{returnTypeValue}";
        }

        internal void SetReturn(object returnValue) {
            this.returnValue = CleanUp(returnValue);
            InfoContainer.ExtractAndModifyInfo(typeof(DebugEntry), ref this.returnValue, ref Icons);

            DisplayedCallerSignature += $" {(returnValueFormatting ?? (x => x))(this.returnValue)}";
        }

        private string CleanUp(object type) {
            return Regex.Replace(type.SafeString("unknown"), @"\w+\.|`\d", string.Empty)
                .Replace("Void", "void")
                .Replace("Boolean", "bool");
        }

        public void OpenCaller() {
            StackFrame frame  = stackFrames?.FirstOrDefault();
            string     path   = filePath;
            int        line   = lineNumber;
            int        column = columnNumber;

            if (frame != null) {
                path   = frame.GetFileName();
                line   = frame.GetFileLineNumber();
                column = frame.GetFileColumnNumber();
            }

            if (path.IsNullOrWhiteSpace())
                return;

            path = path.Replace('\\', '/');
            Object asset = path.Contains("Assets/") ? AssetDatabase.LoadMainAssetAtPath(path.StartAt("Assets/")) : null;

            if (asset)
                AssetDatabase.OpenAsset(asset, line, column);
            else if (System.IO.File.Exists(path))
                UnityEditorInternal.InternalEditorUtility.OpenFileAtLineExternal(path, line, column);
        }

        public override string ToString() =>
            Details
                .Select(d => d.details)
                .Prepend($"{(IsError ? "[ERROR] " : string.Empty)}{(IsEvent ? Received ? "[RECEIVED] " : "[SENT] " : string.Empty)}DebugEntry: {DisplayedCallerSignature} {DisplayedDetails}")
                .Append(guid.ToString())
                .Where(s => !s.IsNullOrEmpty())
                .Select(s => s.Unformatted())
                .JoinSmart("\n");

#endif
    }

}
#endif