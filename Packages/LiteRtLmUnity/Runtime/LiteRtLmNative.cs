// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Takashi Yoshinaga

#if UNITY_EDITOR_OSX || UNITY_EDITOR_WIN

using System;
using System.Runtime.InteropServices;
using System.Text;

namespace LiteRtLmUnity
{
    /// <summary>A LiteRT-LM C API call that did not succeed.</summary>
    internal sealed class LiteRtLmException : Exception
    {
        public LiteRtLmException(string message) : base(message)
        {
        }
    }

    /// <summary>
    /// The subset of the LiteRT-LM C API that the in-Editor backend needs.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The library is a prebuilt one from the LiteRT-LM releases:
    /// <c>libCLiteRTLM_mac.dylib</c> on macOS and <c>litert-lm.dll</c> on
    /// Windows. Neither is tracked by Git because of its size, so
    /// <c>Tools &gt; LiteRT-LM &gt; Install Editor Native Library</c> downloads it.
    /// Until it is installed every entry point throws
    /// <see cref="DllNotFoundException"/>, which the backend turns into an
    /// on-screen message.
    /// </para>
    /// <para>
    /// The declarations follow C API 1.x, which LiteRT-LM introduced in v0.19.0:
    /// every function that can fail returns a status code, and results come back
    /// through a trailing out parameter. Older libraries export the same names
    /// with different signatures, so a library installed before that release has
    /// to be installed again.
    /// </para>
    /// <para>
    /// Strings cross the boundary as explicitly UTF-8 encoded bytes rather than
    /// through the default marshaller, because prompts are routinely written in
    /// Japanese and the default is not guaranteed to be UTF-8.
    /// </para>
    /// </remarks>
    internal static class LiteRtLmNative
    {
#if UNITY_EDITOR_WIN
        private const string Library = "litert-lm";
#else
        private const string Library = "CLiteRTLM_mac";
#endif

        /// <summary>Matches <c>kLiteRtLmStatusOk</c> in <c>c/error_reporter.h</c>.</summary>
        public const int StatusOk = 0;

        /// <summary>Matches <c>LiteRtLmSamplerType</c> in <c>c/engine.h</c>.</summary>
        public const int SamplerTypeTopK = 1;

        /// <summary>Matches <c>LiteRtLmLogSeverity</c> in <c>c/engine.h</c>.</summary>
        public const int LogSeverityWarning = 3;

        // --- Logging ----------------------------------------------------------

        [DllImport(Library, EntryPoint = "litert_lm_set_min_log_level")]
        public static extern int SetMinLogLevel(int severity);

        // --- Errors -----------------------------------------------------------

        [DllImport(Library, EntryPoint = "litert_lm_get_last_error_message")]
        private static extern IntPtr GetLastErrorMessageNative();

        // --- Engine settings --------------------------------------------------

        [DllImport(Library, EntryPoint = "litert_lm_engine_settings_create")]
        private static extern int EngineSettingsCreateNative(
            byte[] modelPath,
            byte[] backend,
            byte[] visionBackend,
            byte[] audioBackend,
            out IntPtr result);

        [DllImport(Library, EntryPoint = "litert_lm_engine_settings_set_max_num_images")]
        public static extern int EngineSettingsSetMaxNumImages(IntPtr settings, int maxNumImages);

        [DllImport(Library, EntryPoint = "litert_lm_engine_settings_set_cache_dir")]
        private static extern int EngineSettingsSetCacheDirNative(IntPtr settings, byte[] cacheDir);

        [DllImport(Library, EntryPoint = "litert_lm_engine_settings_delete")]
        public static extern void EngineSettingsDelete(IntPtr settings);

        // --- Engine -----------------------------------------------------------

        [DllImport(Library, EntryPoint = "litert_lm_engine_create")]
        public static extern int EngineCreate(IntPtr settings, out IntPtr result);

        [DllImport(Library, EntryPoint = "litert_lm_engine_delete")]
        public static extern void EngineDelete(IntPtr engine);

        // --- Sampler ----------------------------------------------------------

        [DllImport(Library, EntryPoint = "litert_lm_sampler_params_create")]
        public static extern int SamplerParamsCreate(int samplerType, out IntPtr result);

        [DllImport(Library, EntryPoint = "litert_lm_sampler_params_set_top_k")]
        public static extern int SamplerParamsSetTopK(IntPtr parameters, int topK);

        [DllImport(Library, EntryPoint = "litert_lm_sampler_params_set_top_p")]
        public static extern int SamplerParamsSetTopP(IntPtr parameters, float topP);

        [DllImport(Library, EntryPoint = "litert_lm_sampler_params_set_temperature")]
        public static extern int SamplerParamsSetTemperature(IntPtr parameters, float temperature);

        [DllImport(Library, EntryPoint = "litert_lm_sampler_params_set_seed")]
        public static extern int SamplerParamsSetSeed(IntPtr parameters, int seed);

        [DllImport(Library, EntryPoint = "litert_lm_sampler_params_delete")]
        public static extern void SamplerParamsDelete(IntPtr parameters);

        // --- Session config ---------------------------------------------------

        [DllImport(Library, EntryPoint = "litert_lm_session_config_create")]
        public static extern int SessionConfigCreate(out IntPtr result);

        [DllImport(Library, EntryPoint = "litert_lm_session_config_set_sampler_params")]
        public static extern int SessionConfigSetSamplerParams(IntPtr config, IntPtr samplerParams);

        [DllImport(Library, EntryPoint = "litert_lm_session_config_set_max_output_tokens")]
        public static extern int SessionConfigSetMaxOutputTokens(IntPtr config, int maxOutputTokens);

        [DllImport(Library, EntryPoint = "litert_lm_session_config_delete")]
        public static extern void SessionConfigDelete(IntPtr config);

        // --- Thinking config --------------------------------------------------

        [DllImport(Library, EntryPoint = "litert_lm_thinking_config_create")]
        public static extern int ThinkingConfigCreate(out IntPtr result);

        [DllImport(Library, EntryPoint = "litert_lm_thinking_config_set_enable_thinking")]
        public static extern int ThinkingConfigSetEnableThinking(
            IntPtr config,
            [MarshalAs(UnmanagedType.I1)] bool enableThinking);

        [DllImport(Library, EntryPoint = "litert_lm_thinking_config_set_thinking_token_budget")]
        public static extern int ThinkingConfigSetTokenBudget(IntPtr config, int tokenBudget);

        [DllImport(Library, EntryPoint = "litert_lm_thinking_config_delete")]
        public static extern void ThinkingConfigDelete(IntPtr config);

        // --- Conversation config ----------------------------------------------

        [DllImport(Library, EntryPoint = "litert_lm_conversation_config_create")]
        public static extern int ConversationConfigCreate(out IntPtr result);

        [DllImport(Library, EntryPoint = "litert_lm_conversation_config_set_session_config")]
        public static extern int ConversationConfigSetSessionConfig(IntPtr config, IntPtr sessionConfig);

        [DllImport(Library, EntryPoint = "litert_lm_conversation_config_set_system_message")]
        private static extern int ConversationConfigSetSystemMessageNative(IntPtr config, byte[] systemMessage);

        [DllImport(Library, EntryPoint = "litert_lm_conversation_config_set_thinking_config")]
        public static extern int ConversationConfigSetThinkingConfig(IntPtr config, IntPtr thinkingConfig);

        [DllImport(Library, EntryPoint = "litert_lm_conversation_config_delete")]
        public static extern void ConversationConfigDelete(IntPtr config);

        // --- Conversation -----------------------------------------------------

        [DllImport(Library, EntryPoint = "litert_lm_conversation_create")]
        public static extern int ConversationCreate(IntPtr engine, IntPtr config, out IntPtr result);

        [DllImport(Library, EntryPoint = "litert_lm_conversation_delete")]
        public static extern void ConversationDelete(IntPtr conversation);

        [DllImport(Library, EntryPoint = "litert_lm_conversation_send_message")]
        private static extern int ConversationSendMessageNative(
            IntPtr conversation,
            byte[] messageJson,
            byte[] extraContext,
            IntPtr optionalArgs,
            out IntPtr response);

        [DllImport(Library, EntryPoint = "litert_lm_json_response_get_string")]
        private static extern int JsonResponseGetStringNative(IntPtr response, out IntPtr json);

        [DllImport(Library, EntryPoint = "litert_lm_json_response_delete")]
        public static extern void JsonResponseDelete(IntPtr response);

        // --- Managed wrappers -------------------------------------------------

        public static int EngineSettingsCreate(string modelPath, string backend, out IntPtr result)
        {
            // The audio backend stays unset: this sample never sends audio, and
            // asking for one only makes the engine load more than it needs.
            return EngineSettingsCreateNative(
                ToUtf8(modelPath),
                ToUtf8(backend),
                ToUtf8(backend),
                null,
                out result);
        }

        public static int EngineSettingsSetCacheDir(IntPtr settings, string cacheDir)
        {
            return EngineSettingsSetCacheDirNative(settings, ToUtf8(cacheDir));
        }

        public static int ConversationConfigSetSystemMessage(IntPtr config, string systemMessage)
        {
            return ConversationConfigSetSystemMessageNative(config, ToUtf8(systemMessage));
        }

        public static int ConversationSendMessage(
            IntPtr conversation,
            string messageJson,
            out IntPtr response)
        {
            return ConversationSendMessageNative(
                conversation,
                ToUtf8(messageJson),
                null,
                IntPtr.Zero,
                out response);
        }

        public static int JsonResponseGetString(IntPtr response, out string json)
        {
            int status = JsonResponseGetStringNative(response, out IntPtr pointer);

            // The string belongs to the response object, so it is copied here.
            json = FromUtf8(pointer);
            return status;
        }

        /// <summary>
        /// Throws when <paramref name="status"/> reports a failure, with the
        /// reason the library recorded for it.
        /// </summary>
        /// <remarks>
        /// The library keeps the message per thread and replaces it on the next
        /// failure, so this has to run on the calling thread, straight after the
        /// call it checks.
        /// </remarks>
        public static void ThrowIfFailed(int status)
        {
            if (status == StatusOk)
            {
                return;
            }

            string reason = FromUtf8(GetLastErrorMessageNative());
            throw new LiteRtLmException(
                string.IsNullOrWhiteSpace(reason) ? $"LiteRT-LM status {status}" : reason);
        }

        private static byte[] ToUtf8(string value)
        {
            if (value == null)
            {
                return null;
            }

            // The C API expects a null-terminated string, which the UTF8 encoder
            // does not add on its own.
            byte[] encoded = Encoding.UTF8.GetBytes(value);
            var terminated = new byte[encoded.Length + 1];
            Buffer.BlockCopy(encoded, 0, terminated, 0, encoded.Length);
            terminated[encoded.Length] = 0;
            return terminated;
        }

        private static string FromUtf8(IntPtr pointer)
        {
            return pointer == IntPtr.Zero
                ? string.Empty
                : Marshal.PtrToStringUTF8(pointer) ?? string.Empty;
        }
    }
}

#endif
