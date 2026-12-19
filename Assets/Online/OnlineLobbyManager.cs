
using System;
using System.Collections.Generic;
using Unity.Services.Authentication;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace KTC.Online
{
    public class OnlineLobbyManager : MonoBehaviour
    {
        private const int UI_FONT_SIZE = 24;
        private const int BUTTON_HEIGHT = 50;
        private const int PLAYER_ID_DISPLAY_LENGTH = 8;

        private const float UI_WIDTH = 400f;
        private const float UI_HEIGHT = 500f;
        private const float FIELD_WIDTH = 250f;
        private const float UI_SPACE = 10f;
        private const float UI_BUTTON_HEIGHT = 50f;

        private const string TITLE_MESSAGE = "ONLINE ROOM";
        private const string CREATE_MESSAGE = "Create Room";
        private const string JOIN_MESSAGE = "Join Room";
        private const string CODE_MESSAGE = "Room Code";
        private const string WAITING_MESSAGE = "Waiting...";
        private const string PROCESSING_MESSAGE = "Processing...";
        private const string ROOM_CREATED_MESSAGE = "Room created!";
        private const string ROOM_JOINED_MESSAGE = "Room joined!";
        private const string ROOM_CREATED_LOG_FORMAT =
            "Room created. Code: {0}";
        private const string ROOM_JOINED_LOG_MESSAGE =
            "Successfully joined the room.";

        private const string PLAYER_COUNT_FORMAT =
            "Players: {0} / {1}";
        private const string PLAYER_FORMAT =
            "Player {0}: {1}";
        private const string EMPTY_FORMAT =
            "Player {0}: Empty";

        private ISession _session = null;
        private string _joinCode = string.Empty;
        private string _statusMessage = WAITING_MESSAGE;

        private bool _isProcessing = false;
        private bool _isReady = false;

        private void OnGUI()
        {
            GUILayout.BeginArea(
                new Rect(
                    (Screen.width - UI_WIDTH) / 2f,
                    (Screen.height - UI_HEIGHT) / 2f,
                    UI_WIDTH,
                    UI_HEIGHT
                )
            );

            GUI.skin.label.fontSize = UI_FONT_SIZE;
            GUI.skin.button.fontSize = UI_FONT_SIZE;
            GUI.skin.textField.fontSize = UI_FONT_SIZE;

            GUILayout.Label(TITLE_MESSAGE);
            GUILayout.Space(UI_SPACE);

            GUI.enabled =
                !_isProcessing && OnlineInitializer.IsReady;

            if (GUILayout.Button(
                CREATE_MESSAGE,
                GUILayout.Height(BUTTON_HEIGHT)
            ))
            {
                CreateRoomAsync();
            }

            GUILayout.Space(UI_SPACE);
            GUILayout.Label(CODE_MESSAGE);

            _joinCode = GUILayout.TextField(
                _joinCode,
                GUILayout.Width(FIELD_WIDTH)
            );

            if (GUILayout.Button(
                JOIN_MESSAGE,
                GUILayout.Height(BUTTON_HEIGHT)
            ))
            {
                JoinRoomAsync();
            }

            GUI.enabled = true;

            GUILayout.Space(UI_SPACE);
            GUILayout.Label(_statusMessage);

            if (_session != null)
            {
                if (_session.IsHost)
                {
                    GUILayout.Label(ConstOnline.HOST_MESSAGE);
                }
                else
                {
                    GUILayout.Label(ConstOnline.CLIENT_MESSAGE);
                }
            }

            DrawPlayerList();

            GUILayout.EndArea();
        }

        private async void CreateRoomAsync()
        {
            if (_isProcessing || !OnlineInitializer.IsReady)
            {
                return;
            }

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                return;
            }

            _isProcessing = true;
            _statusMessage = PROCESSING_MESSAGE;

            try
            {
                SessionOptions sessionOptions = new SessionOptions
                {
                    MaxPlayers = ConstOnline.MAX_PLAYERS
                };

                _session =
                    await MultiplayerService.Instance.CreateSessionAsync(
                        sessionOptions
                    );

                _joinCode = _session.Code;
                _statusMessage = ROOM_CREATED_MESSAGE;

                Debug.LogFormat(
                    ROOM_CREATED_LOG_FORMAT,
                    _session.Code
                );
            }
            catch (Exception exception)
            {
                _statusMessage = exception.Message;
                Debug.LogException(exception);
            }
            finally
            {
                _isProcessing = false;
            }
        }

        private async void JoinRoomAsync()
        {
            if (_isProcessing || !OnlineInitializer.IsReady)
            {
                return;
            }

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(_joinCode))
            {
                return;
            }

            _isProcessing = true;
            _statusMessage = PROCESSING_MESSAGE;

            try
            {
                _session =
                    await MultiplayerService.Instance.JoinSessionByCodeAsync(
                        _joinCode.Trim()
                    );

                _statusMessage = ROOM_JOINED_MESSAGE;

                Debug.Log(ROOM_JOINED_LOG_MESSAGE);
            }
            catch (Exception exception)
            {
                _statusMessage = exception.Message;
                Debug.LogException(exception);
            }
            finally
            {
                _isProcessing = false;
            }
        }

        private void DrawPlayerList()
        {
            if (_session == null)
            {
                return;
            }

            GUILayout.Space(UI_SPACE);

            int readyCount = 0;
            int playerNumber = 1;

            foreach (IReadOnlyPlayer player in _session.Players)
            {
                string playerId = player.Id;

                if (playerId.Length > PLAYER_ID_DISPLAY_LENGTH)
                {
                    playerId = playerId.Substring(
                        0,
                        PLAYER_ID_DISPLAY_LENGTH
                    );
                }

                string readyStatus = ConstOnline.NOT_READY_MESSAGE;

                if (player.Properties.TryGetValue(
                    ConstOnline.READY_PROPERTY_KEY,
                    out PlayerProperty readyProperty
                ))
                {
                    if (readyProperty.Value == ConstOnline.READY_TRUE_VALUE)
                    {
                        readyStatus = ConstOnline.READY_MESSAGE;
                        readyCount++;
                    }
                }

                GUILayout.Label(
                    string.Format(
                        PLAYER_FORMAT,
                        playerNumber,
                        playerId
                    )
                );

                GUILayout.Label(readyStatus);

                playerNumber++;
            }

            while (playerNumber <= ConstOnline.MAX_PLAYERS)
            {
                GUILayout.Label(
                    string.Format(
                        EMPTY_FORMAT,
                        playerNumber
                    )
                );

                playerNumber++;
            }

            GUILayout.Space(UI_SPACE);

            GUILayout.Label(
                string.Format(
                    ConstOnline.READY_COUNT_FORMAT,
                    readyCount,
                    ConstOnline.MAX_PLAYERS
                )
            );

            if (readyCount == ConstOnline.MAX_PLAYERS &&
                _session.Players.Count == ConstOnline.MAX_PLAYERS)
            {
                GUILayout.Label(ConstOnline.ALL_READY_MESSAGE);
            }
        }

        private async void SetReadyAsync(bool isReady)
        {
            if (_session == null || _isProcessing)
            {
                return;
            }

            _isProcessing = true;

            try
            {
                string readyValue = isReady
                    ? ConstOnline.READY_TRUE_VALUE
                    : ConstOnline.READY_FALSE_VALUE;

                Dictionary<string, PlayerProperty> properties =
                    new Dictionary<string, PlayerProperty>
                    {
                        {
                            ConstOnline.READY_PROPERTY_KEY,
                            new PlayerProperty(
                                value: readyValue,
                                visibility:
                                    VisibilityPropertyOptions.Member
                            )
                        }
                    };

                _session.CurrentPlayer.SetProperties(properties);

                await _session.SaveCurrentPlayerDataAsync();

                _isReady = isReady;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
            finally
            {
                _isProcessing = false;
            }
        }
    }
}
