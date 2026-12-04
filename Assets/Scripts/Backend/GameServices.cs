using System.Threading.Tasks;
using UnityEngine;

using Unity.Services.Core;
using Unity.Services.Core.Environments;
using Unity.Services.Authentication;

namespace NodeWar.Backend
{
    /// <summary>Shares UGS initialization and authentication across service callers.</summary>
    public static class GameServices
    {
        public const string DevelopmentEnvironment = "development";
        public const string ProductionEnvironment = "production";

        private static Task ready;

        // Reset like the project's other statics, so turning domain reload off
        // never lets a Task from the last play session skip sign-in for this one.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnEnterPlayMode()
        {
            ready = null;
        }

        /// <summary>Null lets Editor settings decide; development builds stay out of production.</summary>
        public static string BuildEnvironment
        {
            get
            {
#if UNITY_EDITOR
                return null;
#elif DEVELOPMENT_BUILD
                return DevelopmentEnvironment;
#else
                return ProductionEnvironment;
#endif
            }
        }

        /// <summary>Shares an attempt, retrying after failure or sign-out.</summary>
        public static Task EnsureReadyAsync()
        {
            bool signedOutSince = ready != null && ready.Status == TaskStatus.RanToCompletion
                && !AuthenticationService.Instance.IsSignedIn;
            if (ready == null || ready.IsFaulted || ready.IsCanceled || signedOutSince)
                ready = InitializeAndSignInAsync();
            return ready;
        }

        /// <summary>Initializes UGS without creating a guest during existing-account sign-in.</summary>
        public static async Task InitializeAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                var options = new InitializationOptions();
                string environment = BuildEnvironment;
                if (environment != null)
                    options.SetEnvironmentName(environment);

                await UnityServices.InitializeAsync(options);
                Debug.Log("[GameServices] Initialised, environment: "
                    + (environment ?? "Editor setting"));
            }
        }

        private static async Task InitializeAndSignInAsync()
        {
            await InitializeAsync();

            // With a cached session token this resumes whoever the device last
            // was, linked or not; only a device with none gets a new guest.
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
    }
}
