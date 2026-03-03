using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.AddressableAssets;
#if !UNITY_2023_1_OR_NEWER
using UnityEditor.AddressableAssets.HostingServices;
#endif
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Arbelos.BuildUtility.Runtime;
using UnityEngine.Networking;
using Newtonsoft.Json;



namespace Arbelos.BuildUtility.Editor
{
    public class CustomBuildTools : EditorWindow
    {
        //This window ref
        private static CustomBuildTools window;

        //Variables
        //Main 3 layouts
        Texture2D headerSectionTexture;
        Texture2D bodySectionTexture;
        Texture2D footerSectionTexture;

        Color headerSectionColor = new Color(163.0f / 255.0f, 163.0f / 255.0f, 163.0f / 255.0f);
        Color bodySectionColor = new Color(56.0f / 255.0f, 56.0f / 255.0f, 56.0f / 255.0f);
        Color footerSectionColor = new Color(163.0f / 255.0f, 163.0f / 255.0f, 163.0f / 255.0f);

        Rect headerSection;
        Rect bodySection;
        Rect footerSection;

        //Style Class
        GUISkin styleSkin;

        //Data Variables
        private AddressableAssetSettings assetSettings;
        private AddressableAssetProfileSettings assetProfileSettings;
#if !UNITY_2023_1_OR_NEWER
        private IHostingService localHostingService;
#endif
        private int currentSelectedProfileIndex = 0;
        private string[] addressableProfileNames = new string[] { };

        //Build Variables
        BuildPlayerOptions customBuildOptions = new BuildPlayerOptions();
        bool alwaysAllowHTTP = true;
        bool cleanPlayerAddressablesBuild = true;
        bool developmentBuild = false;
        bool scriptDebugging = false;
        bool waitForManagedDebugger = false;
        bool autoConnectProfiler = false;
        bool deepProfilingSupport = false;
        bool buildAndRun = false;
        bool isBuilding = false;

        //Project Saved Data
        ProjectData currentProjectData = null;
        private string vizplayDeveloperKey = string.Empty;
        private string gameName = string.Empty;

        private GamesResponse _gameResponse;
        private bool _loading;
        private bool _fetchedGames = false;
        private int _selectedGameIndex;
        string[] gameNames =>
            _fetchedGames
                ? _gameResponse.games.Select(g => g.title).ToArray()
                : Array.Empty<string>();

        [MenuItem("Build Utility/Vizplay Build Tool")]
        static void OpenWindow()
        {
            //Create a window 
            window = (CustomBuildTools)GetWindow(typeof(CustomBuildTools));
            window.titleContent = new GUIContent("Vizplay Build Tool");

            //Set min size of the window
            window.minSize = new Vector2(800, 800);
            window.maxSize = new Vector2(800, 800);

            //Display the window on screen
            window.Show();
        }

        private void OnEnable()
        {
            InitTextures();
            InitAuthoringVariables();
        }

        private void OnDisable()
        {
            vizplayDeveloperKey = string.Empty;
        }

        void InitTextures()
        {
            headerSectionTexture = new Texture2D(1, 1);
            headerSectionTexture.SetPixel(0, 0, headerSectionColor);
            headerSectionTexture.Apply();

            bodySectionTexture = new Texture2D(1, 1);
            bodySectionTexture.SetPixel(0, 0, bodySectionColor);
            bodySectionTexture.Apply();

            footerSectionTexture = new Texture2D(1, 1);
            footerSectionTexture.SetPixel(0, 0, footerSectionColor);
            footerSectionTexture.Apply();
        }

        void InitAuthoringVariables()
        {
            //Style Variables Setup
            //NAME OF THE CUSTOM GUI SKIN WE CREATED
            styleSkin = Resources.Load<GUISkin>("BuildUtilityGUISkin");

            //Init Addressable Profile Data
            InitAddressableProfileData();

            currentProjectData = Resources.Load<ProjectData>("BuildUtilityProjectData");

            if (currentProjectData == null)
            {
                Debug.LogError("BUILD UTILITY - Project Data File not found. Please create a ProjectData asset in the Resources folder and assign the values.");
            }
        }

        void InitAddressableProfileData()
        {
#if UNITY_2022_3_OR_NEWER
            var httpSavedOption = PlayerPrefs.GetString("BuildUtility_InsecureHTTPAllowed");
            if(string.IsNullOrEmpty(httpSavedOption))
            {
                alwaysAllowHTTP = true;
                PlayerPrefs.SetString("BuildUtility_InsecureHTTPAllowed", "true");
            }
            else
            {
                if(httpSavedOption == "true")
                {
                    alwaysAllowHTTP = true;
                }
                else if(httpSavedOption == "false")
                {
                    alwaysAllowHTTP = false;
                }
            }


            if(alwaysAllowHTTP)
            {
                PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
            }
            else
            {
                PlayerSettings.insecureHttpOption = InsecureHttpOption.NotAllowed;
            }
#endif

            assetSettings = AddressableAssetSettingsDefaultObject.Settings;
            assetProfileSettings = assetSettings.profileSettings;
            addressableProfileNames = assetProfileSettings.GetAllProfileNames().ToArray();
            var activeProfileName = assetProfileSettings.GetProfileName(assetSettings.activeProfileId);
            currentSelectedProfileIndex = Array.IndexOf(addressableProfileNames, activeProfileName);
#if !UNITY_2023_1_OR_NEWER
            localHostingService = assetSettings.HostingServicesManager.HostingServices.First();
#endif
            if (addressableProfileNames[currentSelectedProfileIndex] != "EditorHosted")
            {
#if UNITY_2022_3_OR_NEWER
                if(!alwaysAllowHTTP)
                {
                    PlayerSettings.insecureHttpOption = InsecureHttpOption.NotAllowed;
                }
#endif
#if !UNITY_2023_1_OR_NEWER
                if (localHostingService != null && localHostingService.IsHostingServiceRunning)
                {
                    localHostingService.StopHostingService();
                }
#endif
            }
            else
            {
#if UNITY_2022_3_OR_NEWER
                if (!alwaysAllowHTTP)
                {
                    PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
                }
#endif
#if !UNITY_2023_1_OR_NEWER
                if (localHostingService != null && !localHostingService.IsHostingServiceRunning)
                {
                    localHostingService.StartHostingService();
                }
#endif
            }

            //Initially save the addressable profile data to make sure latest changes are saved
            UpdateAddressableProfileData(addressableProfileNames[currentSelectedProfileIndex], assetSettings.activeProfileId);
        }

        private void OnGUI()
        {
            DrawLayouts();
            DrawHeader();
            DrawBody();
            DrawFooter();
        }

        private void DrawFooter()
        {
            //This acts like a open and close curly brackets. All the content drawn inside this will be on Header Rect
            GUILayout.BeginArea(footerSection);

            GUILayout.EndArea();
        }

        private void DrawBody()
        {
            GUILayout.BeginArea(bodySection);
            GUILayout.BeginVertical();

            GUILayout.Space(20);
   


            if (addressableProfileNames[currentSelectedProfileIndex] != "EditorHosted")
            {
                GUILayout.Space(20);

                //GUILayout.BeginHorizontal();
                //GUILayout.Space(20);
                //GUILayout.Label($"Game Title: ", styleSkin.GetStyle("BuildToolLabel"), GUILayout.ExpandWidth(false));

                //GUILayout.Space(105);

                //string game = EditorPrefs.GetString("gameName", "");

                //gameName = EditorGUILayout.TextField(game, GUILayout.Height(25), GUILayout.Width(350), GUILayout.ExpandWidth(false));

                //EditorPrefs.SetString("gameName", gameName);

                //GUILayout.EndHorizontal();

                GUILayout.Space(20);

                GUILayout.BeginHorizontal();
                GUILayout.Space(20);
                GUILayout.Label($"Vizplay Developer Key: ", styleSkin.GetStyle("BuildToolLabel"), GUILayout.ExpandWidth(false));

                GUILayout.Space(20);

                //string key = EditorPrefs.GetString("vizplay_dev_key", "");
                EditorGUI.BeginDisabledGroup(true);
                vizplayDeveloperKey = EditorGUILayout.TextField(currentProjectData.vizplaySDKKey, GUILayout.Height(25), GUILayout.Width(350), GUILayout.ExpandWidth(false));
                EditorGUI.EndDisabledGroup();
                //EditorPrefs.SetString("vizplay_dev_key", vizplayDeveloperKey);

                GUILayout.EndHorizontal();
            }

            GUILayout.Space(20);

            if (!_fetchedGames)
                FetchGames(vizplayDeveloperKey);

            if (gameNames.Length > 0)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Space(20);
                GUILayout.Label($"Selected Game: ", styleSkin.GetStyle("BuildToolLabel"), GUILayout.ExpandWidth(false));

                GUILayout.Space(74);

                int key = EditorPrefs.GetInt("selected_game_index", -1);

                _selectedGameIndex = EditorGUILayout.Popup(
                    key,
                    gameNames,
                      GUILayout.Width(200)
                );

                EditorPrefs.SetInt("selected_game_index", _selectedGameIndex);
                GUILayout.Space(20);
                GUILayout.EndHorizontal();


                GUILayout.Space(20);

                GUILayout.BeginHorizontal();
                GUILayout.Space(20);
                GUILayout.Label($"Version: ", styleSkin.GetStyle("BuildToolLabel"), GUILayout.ExpandWidth(false));

                GUILayout.Space(130);

                //string key = EditorPrefs.GetString("vizplay_dev_key", "");
                EditorGUI.BeginDisabledGroup(true);
                EditorGUILayout.TextField(_gameResponse.games[_selectedGameIndex].channels.dev.latestVersionId, GUILayout.Height(25), GUILayout.Width(350), GUILayout.ExpandWidth(false));
                EditorGUI.EndDisabledGroup();
                //EditorPrefs.SetString("vizplay_dev_key", vizplayDeveloperKey);

                GUILayout.EndHorizontal();


            }

        

            GUILayout.Space(20);

            GUILayout.BeginHorizontal();
            GUILayout.Space(20);

            GUILayout.Label($"SETTINGS ", styleSkin.GetStyle("BuildToolLabel"), GUILayout.ExpandWidth(false));

            GUILayout.EndHorizontal();

            GUIStyle bg = new GUIStyle("box");
            bg.normal.background = headerSectionTexture;
            bg.margin = new RectOffset(20, 20, 8, 8);

            int settingInnerOffset = 20;

            GUILayout.BeginVertical(bg, GUILayout.Height(120));

            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            GUILayout.Space(settingInnerOffset);
            GUILayout.Label($"Select Addressables Profile: ", styleSkin.GetStyle("BuildToolLabelDark"), GUILayout.ExpandWidth(false));
            EditorGUI.BeginChangeCheck();
            currentSelectedProfileIndex = EditorGUILayout.Popup(currentSelectedProfileIndex, addressableProfileNames, GUILayout.Height(25), GUILayout.Width(200), GUILayout.ExpandWidth(false));
            if (EditorGUI.EndChangeCheck())
            {
                assetSettings.activeProfileId = assetProfileSettings.GetProfileId(addressableProfileNames[currentSelectedProfileIndex]);
                assetSettings.SetDirty(AddressableAssetSettings.ModificationEvent.ActiveProfileSet, null, true, true);
                UpdateAddressableProfileData(addressableProfileNames[currentSelectedProfileIndex], assetSettings.activeProfileId);
                if (addressableProfileNames[currentSelectedProfileIndex] != "EditorHosted")
                {
#if UNITY_2022_3_OR_NEWER
                    PlayerSettings.insecureHttpOption = InsecureHttpOption.NotAllowed;
#endif
#if !UNITY_2023_1_OR_NEWER
                    if (localHostingService != null && localHostingService.IsHostingServiceRunning)
                    {
                        localHostingService.StopHostingService();
                    }
#endif
                }
                else
                {
#if UNITY_2022_3_OR_NEWER
                    PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
#endif
#if !UNITY_2023_1_OR_NEWER
                    if (localHostingService != null && !localHostingService.IsHostingServiceRunning)
                    {
                        localHostingService.StartHostingService();
                    }
#endif
                }
            }
            GUILayout.EndHorizontal();

            // GUILayout.Space(20);

            // GUILayout.BeginHorizontal();
            // GUILayout.Space(20);
            // GUILayout.Label($"Allow HTTP Calls?: ", styleSkin.GetStyle("BuildToolLabel"), GUILayout.ExpandWidth(false));
            // EditorGUI.BeginChangeCheck();
            // alwaysAllowHTTP = EditorGUILayout.Toggle("", alwaysAllowHTTP);
            // if (EditorGUI.EndChangeCheck())
            // {
            //     if(alwaysAllowHTTP)
            //     {
            //         PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
            //         PlayerPrefs.SetString("BuildUtility_InsecureHTTPAllowed", "true");
            //     }
            //     else
            //     {
            //         PlayerSettings.insecureHttpOption = InsecureHttpOption.NotAllowed;
            //         PlayerPrefs.SetString("BuildUtility_InsecureHTTPAllowed", "false");
            //     }
            // }

            // GUILayout.EndHorizontal();

            // GUILayout.Space(20);

            GUILayout.BeginHorizontal();
            GUILayout.Space(settingInnerOffset);
            GUILayout.Label($"Clean Addressables Build (When making a player build)?: ", styleSkin.GetStyle("BuildToolLabelDark"), GUILayout.ExpandWidth(false));
            EditorGUI.BeginChangeCheck();
            cleanPlayerAddressablesBuild = EditorGUILayout.Toggle("", cleanPlayerAddressablesBuild);
            GUILayout.EndHorizontal();

            GUILayout.Space(20);

            GUILayout.BeginHorizontal();
            GUILayout.Space(settingInnerOffset);
            GUILayout.Label($"Development Build ", styleSkin.GetStyle("BuildToolLabelDark"), GUILayout.ExpandWidth(false));

            GUILayout.Space(10);

            EditorGUI.BeginChangeCheck();
            developmentBuild =
                EditorGUILayout.Toggle("", developmentBuild);
            if (EditorGUI.EndChangeCheck())
            {
                if (developmentBuild)
                {
                    //This will add the development build option to the build options enum
                    customBuildOptions.options |= BuildOptions.Development;
                    customBuildOptions.options &= ~BuildOptions.AllowDebugging;
                    customBuildOptions.options &= ~BuildOptions.ConnectWithProfiler;
                    customBuildOptions.options &= ~BuildOptions.EnableDeepProfilingSupport;
                    EditorUserBuildSettings.waitForManagedDebugger = false;
                    scriptDebugging = false;
                    waitForManagedDebugger = false;
                    autoConnectProfiler = false;
                    deepProfilingSupport = false;
                }
                else
                {
                    //This will remove the development build option from the build options enum
                    customBuildOptions.options &= ~BuildOptions.Development;
                    customBuildOptions.options &= ~BuildOptions.AllowDebugging;
                    customBuildOptions.options &= ~BuildOptions.ConnectWithProfiler;
                    customBuildOptions.options &= ~BuildOptions.EnableDeepProfilingSupport;
                    EditorUserBuildSettings.waitForManagedDebugger = false;
                    scriptDebugging = false;
                    waitForManagedDebugger = false;
                    autoConnectProfiler = false;
                    deepProfilingSupport = false;
                }
            }

            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
            if (developmentBuild)
            {
                GUILayout.Space(20);

                GUILayout.BeginHorizontal();
                GUILayout.Space(20);
                GUILayout.Label($"Script Debugging ", styleSkin.GetStyle("BuildToolLabelDark"), GUILayout.ExpandWidth(false));

                GUILayout.Space(10);

                EditorGUI.BeginChangeCheck();
                scriptDebugging =
                    EditorGUILayout.Toggle("", scriptDebugging);
                if (EditorGUI.EndChangeCheck())
                {
                    if (scriptDebugging)
                    {
                        customBuildOptions.options |= BuildOptions.AllowDebugging;
                        EditorUserBuildSettings.waitForManagedDebugger = false;
                        waitForManagedDebugger = false;
                    }
                    else
                    {
                        customBuildOptions.options &= ~BuildOptions.AllowDebugging;
                        EditorUserBuildSettings.waitForManagedDebugger = false;
                        waitForManagedDebugger = false;
                    }
                }

                GUILayout.EndHorizontal();

                if (scriptDebugging)
                {
                    GUILayout.Space(20);

                    GUILayout.BeginHorizontal();
                    GUILayout.Space(20);
                    GUILayout.Label($"Wait for Managed Debugger ", styleSkin.GetStyle("BuildToolLabelDark"), GUILayout.ExpandWidth(false));

                    GUILayout.Space(10);

                    EditorGUI.BeginChangeCheck();
                    waitForManagedDebugger =
                        EditorGUILayout.Toggle("", waitForManagedDebugger);
                    if (EditorGUI.EndChangeCheck())
                    {
                        if (waitForManagedDebugger)
                        {
                            EditorUserBuildSettings.waitForManagedDebugger = true;
                        }
                        else
                        {
                            EditorUserBuildSettings.waitForManagedDebugger = false;
                        }
                    }

                    GUILayout.EndHorizontal();
                }


                //AUTO CONNECT PROFILER SETTING
                GUILayout.Space(20);

                GUILayout.BeginHorizontal();
                GUILayout.Space(20);
                GUILayout.Label($"Auto Connect Profiler ", styleSkin.GetStyle("BuildToolLabel"), GUILayout.ExpandWidth(false));

                GUILayout.Space(10);

                EditorGUI.BeginChangeCheck();
                autoConnectProfiler =
                    EditorGUILayout.Toggle("", autoConnectProfiler);
                if (EditorGUI.EndChangeCheck())
                {
                    if (autoConnectProfiler)
                    {
                        customBuildOptions.options |= BuildOptions.ConnectWithProfiler;
                    }
                    else
                    {
                        customBuildOptions.options &= ~BuildOptions.ConnectWithProfiler;
                    }
                }

                GUILayout.EndHorizontal();

                // DEEP PROFILING SETTING
                GUILayout.Space(20);

                GUILayout.BeginHorizontal();
                GUILayout.Space(20);
                GUILayout.Label($"Deep Profiling Support ", styleSkin.GetStyle("BuildToolLabel"), GUILayout.ExpandWidth(false));

                GUILayout.Space(10);

                EditorGUI.BeginChangeCheck();
                deepProfilingSupport =
                    EditorGUILayout.Toggle("", deepProfilingSupport);
                if (EditorGUI.EndChangeCheck())
                {
                    if (deepProfilingSupport)
                    {
                        customBuildOptions.options |= BuildOptions.EnableDeepProfilingSupport;
                    }
                    else
                    {
                        customBuildOptions.options &= ~BuildOptions.EnableDeepProfilingSupport;
                    }
                }

                GUILayout.EndHorizontal();
            }

            //GUILayout.Space(20);

            //GUILayout.BeginHorizontal();
            //GUILayout.Space(20);
            //if (GUILayout.Button("Build", GUILayout.Height(35), GUILayout.Width(90), GUILayout.ExpandWidth(false)))
            //{
            //    buildAndRun = false;
            //    if (!isBuilding)
            //    {
            //        StartBuild();
            //    }
            //    else
            //    {
            //        Debug.LogWarning("Build already in progress.");
            //    }
            //}

            //GUILayout.Space(35);

            //if (GUILayout.Button("Build and Run", GUILayout.Height(35), GUILayout.Width(90), GUILayout.ExpandWidth(false)))
            //{
            //    buildAndRun = true;
            //    if (!isBuilding)
            //    {
            //        StartBuild();
            //    }
            //    else
            //    {
            //        Debug.LogWarning("Build already in progress.");
            //    }
            //}
            //GUILayout.EndHorizontal();

            GUILayout.Space(20);

            GUILayout.BeginHorizontal();
            GUILayout.Space(20);

            GUILayout.Label($"Build ", styleSkin.GetStyle("BuildToolLabel"), GUILayout.ExpandWidth(false));

            GUILayout.EndHorizontal();


            GUILayout.BeginHorizontal();
            GUILayout.Space(20);
            if (GUILayout.Button("Build Local Game Bundle", GUILayout.Height(35), GUILayout.Width(200), GUILayout.ExpandWidth(false)))
            {
                StartOnlyAddressablesBuild();
            }

            //GUILayout.EndHorizontal();

            //GUILayout.BeginHorizontal();
            GUILayout.Space(20);
            if (GUILayout.Button("Build and Upload Game Bundle", GUILayout.Height(35), GUILayout.Width(200), GUILayout.ExpandWidth(false)))
            {
                StartBuildAndUploadAddressables();
            }

            GUILayout.EndHorizontal();

            GUILayout.Space(20);


            //GUILayout.Space(20);

            //GUILayout.BeginHorizontal();
            //GUILayout.Space(20);
            //if (GUILayout.Button("Update and Upload Previous Addressables Build", GUILayout.Height(35), GUILayout.Width(450), GUILayout.ExpandWidth(false)))
            //{
            //    StartUpdateAndUploadAddressables();
            //}

            //GUILayout.EndHorizontal();

            //GUILayout.Space(20);

            //GUILayout.BeginHorizontal();
            //GUILayout.Space(20);
            //if (GUILayout.Button("Only Update Previous Addressables Build", GUILayout.Height(35), GUILayout.Width(450), GUILayout.ExpandWidth(false)))
            //{
            //    StartOnlyUpdateAddressablesBuild();
            //}

            //GUILayout.EndHorizontal();

            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        private void DrawHeader()
        {
            //This acts like a open and close curly brackets. All the content drawn inside this will be on Header Rect
            GUILayout.BeginArea(headerSection);
            GUILayout.Space(20);
            GUILayout.Label("Vizplay Game Build Tool", styleSkin.GetStyle("BuildToolHeader"));
            GUILayout.EndArea();
        }

        private void DrawLayouts()
        {
            //if any of the textures are null, re-init them
            if (headerSectionTexture == null || bodySectionTexture == null || footerSectionTexture == null)
            {
                InitTextures();
            }

            //HEADER
            //Starting from the top left
            headerSection.x = 0.0f;
            headerSection.y = 0.0f;
            headerSection.width = window.maxSize.x;
            headerSection.height = window.maxSize.y * 0.10f;
            GUI.DrawTexture(headerSection, headerSectionTexture);

            //BODY
            bodySection.x = 0.0f;
            bodySection.y = headerSection.height;
            bodySection.width = window.maxSize.x;
            bodySection.height = window.maxSize.y * 0.85f;
            GUI.DrawTexture(bodySection, bodySectionTexture);

            //FOOTER
            footerSection.x = 0.0f;
            footerSection.y = bodySection.height + headerSection.height;
            footerSection.width = window.maxSize.x;
            footerSection.height = window.maxSize.y * 0.05f;
            GUI.DrawTexture(footerSection, footerSectionTexture);
        }

        private void UpdateAddressableProfileData(string profileName, string profileId)
        {
            GameAddressableData profileData = Resources.Load<GameAddressableData>("GameAddressableData");
            profileData.profileName = profileName;
            profileData.profileId = profileId;
            EditorUtility.SetDirty(profileData);
            AssetDatabase.Refresh();
            Debug.Log("<color=orange>Finished Saving Addressable Game Data file with updated profile info</color>");
        }

        private async Task BuildAddressables()
        {
            await CustomAddressableTools.BuildAddressables();
        }

        private async Task UpdatePreviousAddressablesBuild()
        {
            await CustomAddressableTools.UpdatePreviousAddressablesBuild();
        }

        private void StartBuild()
        {
            EditorApplication.update += BuildPlayer;
        }

        private void StartOnlyAddressablesBuild()
        {
            EditorApplication.update += OnlyBuildAddressables;
        }

        private void StartOnlyUpdateAddressablesBuild()
        {
            EditorApplication.update += OnlyUpdateAddressables;
        }

        private void StartBuildAndUploadAddressables()
        {
            if (String.IsNullOrEmpty(vizplayDeveloperKey))
            {
                Debug.LogError("Please enter a azure shared key in order to upload the addressables.");
                return;
            }
            EditorApplication.update += OnlyBuildAndUploadAddressables;
        }

        private void StartUpdateAndUploadAddressables()
        {
            if (String.IsNullOrEmpty(vizplayDeveloperKey))
            {
                Debug.LogError("Please enter a azure shared key in order to upload the addressables.");
                return;
            }
            EditorApplication.update += OnlyUpdateAndUploadAddressables;
        }

        private async void OnlyBuildAndUploadAddressables()
        {
            if (!isBuilding)
            {
                isBuilding = true;

                EditorApplication.update -= OnlyBuildAndUploadAddressables;

                await BuildAddressables();

                if (addressableProfileNames[currentSelectedProfileIndex] != "EditorHosted")
                {
                    await Uploader.UploadAddressables(
                        vizplayDeveloperKey, 
                        _gameResponse.games[_selectedGameIndex],
                        _gameResponse.games[_selectedGameIndex].channels.dev.latestVersionId
                    );
                }

                isBuilding = false;
            }
        }

        private async void OnlyUpdateAndUploadAddressables()
        {
            if (!isBuilding)
            {
                isBuilding = true;

                EditorApplication.update -= OnlyUpdateAndUploadAddressables;

                await UpdatePreviousAddressablesBuild();

                if (addressableProfileNames[currentSelectedProfileIndex] != "EditorHosted")
                {
                    await Uploader.UploadAddressables(
                        vizplayDeveloperKey, 
                        _gameResponse.games[_selectedGameIndex], 
                        _gameResponse.games[_selectedGameIndex].channels.dev.latestVersionId
                    );
                }

                isBuilding = false;
            }
        }

        private async void OnlyBuildAddressables()
        {
            if (!isBuilding)
            {
                isBuilding = true;

                EditorApplication.update -= OnlyBuildAddressables;

                await BuildAddressables();

                isBuilding = false;
            }
        }

        private async void OnlyUpdateAddressables()
        {
            if (!isBuilding)
            {
                isBuilding = true;

                EditorApplication.update -= OnlyUpdateAddressables;

                await UpdatePreviousAddressablesBuild();

                isBuilding = false;
            }
        }

        private async void BuildPlayer()
        {
            if (!isBuilding)
            {
                isBuilding = true;
                // Remove the delegate to ensure it runs only once
                EditorApplication.update -= BuildPlayer;

                SetupAndroidKeystore();

                if (cleanPlayerAddressablesBuild)
                {
                    await BuildAddressables();
                }
                else
                {
                    await UpdatePreviousAddressablesBuild();
                }

                if (addressableProfileNames[currentSelectedProfileIndex] != "EditorHosted")
                {
                    await AzureUtilities.UploadAddressables(vizplayDeveloperKey);
                }

                string path = "";
                //Copy current build player settings
                customBuildOptions = BuildPlayerWindow.DefaultBuildMethods.GetBuildPlayerOptions(customBuildOptions);
                path = customBuildOptions.locationPathName;

                if (buildAndRun)
                {
                    Debug.Log("<color=orange>Building Player and will auto run when completed.</color>");
                    customBuildOptions.options |= BuildOptions.AutoRunPlayer;
                    customBuildOptions.options &= ~BuildOptions.ShowBuiltPlayer;
                }
                else if (!buildAndRun)
                {
                    Debug.Log("<color=orange>Building Player.</color>");
                    customBuildOptions.options |= BuildOptions.ShowBuiltPlayer;
                    customBuildOptions.options &= ~BuildOptions.AutoRunPlayer;
                }
                if (!String.IsNullOrEmpty(path))
                {
                    await BuildGame();
                }
                else
                {
                    // Reset the building flag
                    isBuilding = false;
                }
                // Reset the building flag
                isBuilding = false;
            }
        }

        private async Task BuildGame()
        {
            var buildCompletionSource = new TaskCompletionSource<bool>();

            // Start the build process
            BuildReport report = null;
            EditorApplication.update += OnBuildComplete;

            // This function will be called in each editor update loop until the build is complete
            void OnBuildComplete()
            {
                // Check if the build has completed
                if (report != null)
                {
                    // Unsubscribe from the update event
                    EditorApplication.update -= OnBuildComplete;
                    // Set the task completion source result
                    buildCompletionSource.SetResult(true);
                }
            }

            // Run the build synchronously
            report = BuildPipeline.BuildPlayer(customBuildOptions);

            // Await the task completion source
            await buildCompletionSource.Task;

            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log("Build succeeded: " + summary.totalSize + " bytes");
            }

            if (summary.result == BuildResult.Failed)
            {
                Debug.Log("Build failed");
            }

            // Reset the building flag
            isBuilding = false;
        }

        private void SetupAndroidKeystore()
        {
            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
            {
                if (string.IsNullOrEmpty(currentProjectData.androidKeyStoreFilePath) || string.IsNullOrEmpty(currentProjectData.androidKeyStoreAliasName) || string.IsNullOrEmpty(currentProjectData.androidKeyStoreAliasPassword) || string.IsNullOrEmpty(currentProjectData.androidKeyStorePassword))
                {
                    Debug.LogError("BUILD UTILITY - Project Data file contains null values.");
                    return;
                }
                PlayerSettings.Android.keystoreName = currentProjectData.androidKeyStoreFilePath;
                PlayerSettings.Android.keystorePass = currentProjectData.androidKeyStorePassword;
                PlayerSettings.Android.keyaliasName = currentProjectData.androidKeyStoreAliasName;
                PlayerSettings.Android.keyaliasPass = currentProjectData.androidKeyStoreAliasPassword;
            }
        }

        private async void FetchGames(string vizplayDeveloperKey)
        {
            _loading = true;
            UnityWebRequest request = new UnityWebRequest("https://getdevgames-t6rhygbsvq-uc.a.run.app", "GET");
            request.SetRequestHeader("vizplay-sdk", vizplayDeveloperKey);
            request.downloadHandler = new DownloadHandlerBuffer();
            await Utilities.SendRequest(request);

            if (request.result == UnityWebRequest.Result.Success)
            {
                string responseBody = request.downloadHandler.text;
                Debug.Log(responseBody);
                Debug.Log($"request {request.downloadHandler.text}");
                var response = JsonConvert.DeserializeObject<GamesResponse>(request.downloadHandler.text);
                _gameResponse = response;
            }
            else
            {
                Debug.LogError(request.error);
            }

            _loading = false;

            Repaint();
            
            _fetchedGames = true;
        }

    }
}
