
using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;

namespace KTC.Online
{
    public class OnlineInitializer : MonoBehaviour
    {
        public static bool IsReady { get; private set; } = false;

        private async void Start()
        {
            await InitializeAsync();
        }

        private async Task InitializeAsync()
        {
            try
            {
                await UnityServices.InitializeAsync();

                if (!AuthenticationService.Instance.IsSignedIn)
                {
                    await AuthenticationService.Instance
                        .SignInAnonymouslyAsync();
                }

                IsReady = true;

                Debug.Log(
                    ConstOnline.SIGN_IN_SUCCESS_MESSAGE
                );

                Debug.LogFormat(
                    ConstOnline.PLAYER_ID_FORMAT,
                    AuthenticationService.Instance.PlayerId
                );
            }
            catch (Exception exception)
            {
                IsReady = false;

                Debug.LogError(
                    ConstOnline.SIGN_IN_FAILED_MESSAGE
                );

                Debug.LogException(exception);
            }
        }
    }
}
