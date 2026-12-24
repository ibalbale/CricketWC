using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEngine;

/// <summary>
/// Creates Windows, Linux, and macOS build profiles for headless setup.
/// Profile assets land under Assets/Settings/Build Profiles.
/// </summary>
public static class CreateDesktopBuildProfiles
{
    const string WindowsGuid = "4e3c793746204150860bf175a9a41a05";
    const string MacGuid = "0d2129357eac403d8b359c2dcbf82502";
    const string LinuxGuid = "cb423bfea44b4d658edb8bc5d91a3024";

    public static void Create()
    {
        try
        {
            Directory.CreateDirectory("Assets/Settings/Build Profiles");
            CreateIfMissing(WindowsGuid, "Windows");
            CreateIfMissing(LinuxGuid, "Linux");
            CreateIfMissing(MacGuid, "macOS");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Desktop build profiles are ready.");
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorApplication.Exit(1);
        }
    }

    static void CreateIfMissing(string platformGuid, string profileName)
    {
        string path = $"Assets/Settings/Build Profiles/{profileName}.asset";
        if (File.Exists(path))
        {
            Debug.Log($"Build profile already exists: {path}");
            return;
        }

        GUID guid = new GUID(platformGuid);
        bool installed = false;
        foreach (InstalledPlatformInfo platform in BuildProfile.GetInstalledPlatformModules())
        {
            if (platform.platformGuid == guid)
            {
                installed = true;
                break;
            }
        }

        if (!installed)
        {
            throw new InvalidOperationException($"Platform module is not installed for {profileName}.");
        }

        BuildProfile.CreateBuildProfile(guid, profileName);
        Debug.Log($"Created build profile {profileName}.");
    }
}
