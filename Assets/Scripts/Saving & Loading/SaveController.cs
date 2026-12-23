using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

public struct SaveNew
{
    public WorldSaveNew world;
    public GameStateSave gameState;
    public HumanSave[] humans;
    public ResearchSave research;
    public TradeSave trade;
    public QuestControllerSave quests;
}


public struct Save
{
    public WorldSave world;
    public GameStateSave gameState;
    public HumanSave[] humans;
    public ResearchSave research;
    public TradeSave trade;
    public QuestControllerSave quests;
}

class LoggingResolver : DefaultContractResolver
{
    protected override JsonProperty CreateProperty(MemberInfo member, MemberSerialization memberSerialization)
    {
        var prop = base.CreateProperty(member, memberSerialization);
        if (prop.PropertyName == "requests")
        {
            Debug.Log($"Property: {prop.PropertyName}, Ignored: {prop.Ignored}");
            var originalProvider = prop.ValueProvider;
            prop.ValueProvider = new LoggingValueProvider(originalProvider, prop.PropertyName);

        }
        return prop;
    }
}
class LoggingValueProvider : IValueProvider
{
    private readonly IValueProvider _original;
    private readonly string _name;

    public LoggingValueProvider(IValueProvider original, string name)
    {
        _original = original;
        _name = name;
    }

    public object GetValue(object target)
    {
        var value = _original.GetValue(target);
        Debug.Log($"Serializing '{_name}': value = {value}");
        return value;
    }

    public void SetValue(object target, object value)
    {
        _original.SetValue(target, value);
    }
}


/// <summary>Unities Saving.</summary>
public class SaveController : MonoBehaviour, IAfterLoad
{
    /// <summary>Action trigger after a succesful saving(to update ui).</summary>
    Action saveUIAction;
    /// <summary>Name of the world.</summary>
    string worldName;

    #region Init
    public void AfterLoad()
    {
        // TODO: return saving
        //SceneRefs.Tick.SubscribeToEvent(() => SaveGame("", true), Tick.TimeEventType.Day);
        UIRefs.PauseMenu.AddSaveAction((s) => SaveGame(s, false));

        saveUIAction += ((IGridMenu)UIRefs.LoadMenu).UpdateButtonState;
        saveUIAction += () => ((IGridMenu)UIRefs.SaveDialog).CloseWindow();

        worldName = SceneRefs.World.worldName;
    }

    void OnApplicationQuit()
    {
        bool level = true;
        bool loaded = false;
        string s;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            s = SceneManager.GetSceneAt(i).name;
            if (s == "Level")
                level = true;
            else if (s == "LoadingScreen")
                loaded = false;
        }
        if (level && loaded)
            SaveGame("", true);
    }

    /// <summary>
    /// Creates a JsonSerializer.
    /// </summary>
    /// <returns>Returns a standardized JsonSerializer</returns>
    public static JsonSerializer PrepSerializer()
    {
        JsonSerializer jsonSerializer = new();
        jsonSerializer.TypeNameHandling = TypeNameHandling.All;
        jsonSerializer.Formatting = Formatting.Indented;
        // Check inheritance and Equals, it can mess thing us a bit.
        // If object A has a field of type B : A, and Equals is returns true, newtonsoft detects a self reference.
        jsonSerializer.ReferenceLoopHandling = ReferenceLoopHandling.Error;
        jsonSerializer.DefaultValueHandling = DefaultValueHandling.Include;
        jsonSerializer.NullValueHandling = NullValueHandling.Include;

        jsonSerializer.ContractResolver = new LoggingResolver();
        return jsonSerializer;
    }
    #endregion

    /// <summary>
    /// Gets save name from path.
    /// </summary>
    /// <param name="path">Path of the save folder.</param>
    /// <returns></returns>
    public static string GetSaveName(string path)
    {
        string s = "";
        int i = path.Length;
        while (true)
        {
            i--;
            if (path[i] == '\\' || path[i] == '/')
                break;
            s += path[i];
        }
        return string.Join("", s.Reverse().ToArray());
    }

    /// <summary>
    /// Checks if there's a saves folder, then tries to save data to a temporaly directory.<br/>
    /// If it succedes calls AfterSave().
    /// </summary>
    /// <param name="autoSave"></param>
    public async void SaveGame(string saveName, bool autoSave)
    {
        if (Directory.GetDirectories($"{Application.persistentDataPath}").FirstOrDefault(q => q == $"{Application.persistentDataPath}/saves") == null)
            Directory.CreateDirectory($"{Application.persistentDataPath}/saves");

        if (!autoSave &&
            Directory.GetDirectories($"{Application.persistentDataPath}/saves/{SceneRefs.World.worldName}")
            .Select(q => GetSaveName(q)).Contains(saveName))
        {
            ConfirmWindow.window.Open(
                async () =>
                {
                    await Save(saveName, autoSave);
                },
                () =>
                {
                },
                "Override save",
                $"Are you sure you want to override this save: <color=\"orange\">{saveName}?");
        }
        else
        {
            if (autoSave)
                SceneRefs.Tick.UIWindowToggle(false);
            await Save(saveName, autoSave);
            if (autoSave)
                SceneRefs.Tick.UIWindowToggle(true);
        }
    }

    /// <summary>
    /// Saves the game state into a temp folder that is then moved elsewhere.
    /// </summary>
    /// <param name="saveName">Name of the new save.</param>
    /// <param name="autoSave">Is it an auto save.</param>
    Task Save(string saveName, bool autoSave)
    {
        string tmpPath = $"{Application.persistentDataPath}/saves/_tmp";
        Directory.CreateDirectory($"{tmpPath}");
        JsonSerializer jsonSerializer = PrepSerializer();
        try
        {
            /* WriteSave(
                $"{tmpPath}/Grid.json",
                jsonSerializer,
                new BuildsAndChunksSave(SaveBuildings(), SaveChunks(), SaveVeins()));

            for (int i = 0; i < MyGrid.NUMBER_OF_LEVELS; i++)
                WriteSave(
                    $"{tmpPath}/Level{i}.json",
                    jsonSerializer,
                    MyGrid.Save(i));

            WriteSave(
                $"{tmpPath}/Humans.json",
                jsonSerializer,
                SceneRefs.Humans.SaveHumans());

            WriteSave(
               $"{tmpPath}/Game State.json",
               jsonSerializer,
               SaveGameState(autoSave)); */

            WriteSave(
               $"{tmpPath}/Research.json",
               jsonSerializer,
               UIRefs.Research.SaveState());

            WriteSave(
               $"{tmpPath}/Trade.json",
               jsonSerializer,
               UIRefs.Trading.SaveState());

            WriteSave(
               $"{tmpPath}/Quests.json",
               jsonSerializer,
               (SceneRefs.QuestController as QuestController).SaveState());

            if (autoSave)
                saveName = "autosave";
            AfterSave(tmpPath, saveName, autoSave);
        }
        catch (Exception e)
        {
            NotificationController.ShowMessage("An error ocured when saving.");
            Debug.LogError("Saving error: " + e);
            foreach (string file in Directory.GetFiles(tmpPath))
            {
                File.Delete(file);
            }
            Directory.Delete($"{tmpPath}");
        }
        return Task.CompletedTask;
    }

    /// <summary>
    /// Moves saves from tmp folder to persistent folder.
    /// </summary>
    /// <param name="tmpPath">Tmp folder path.</param>
    /// <param name="autoSave">Save name.</param>
    void AfterSave(string tmpPath, string saveName, bool autoSave)
    {
        if (worldName == "")
            worldName = "noname";

        string path = $"{Application.persistentDataPath}/saves/{worldName}";
        if (Directory.GetDirectories($"{Application.persistentDataPath}/saves").FirstOrDefault(q => GetSaveName(q) == worldName) == null)
            Directory.CreateDirectory($"{path}");
        path = $"{path}/{saveName}";
        Directory.CreateDirectory(path);

        foreach (string saveFile in Directory.GetFiles(tmpPath))
        {
#if LINUX
            string s = saveFile.Split("/").Last();
#else
            string s = saveFile.Split("\\").Last();
#endif
            if (File.Exists($"{path}/{s}"))
                File.Delete($"{path}/{s}");
            File.Move($"{saveFile}", $"{path}/{s}");
        }

        Directory.Delete($"{tmpPath}");
        NotificationController.ShowMessage(autoSave ? "Autosave" : "Saved succesfuly");
        saveUIAction();
    }


    #region Save Parts
    /* BuildingSave[] SaveBuildings()
    {
        BuildingSave[] bSaves = new BuildingSave[MyGrid.Buildings.Count];
        for (int i = 0; i < bSaves.Length; i++)
        {
            bSaves[i] = MyGrid.Buildings[i].Save() as BuildingSave;
        }
        return bSaves;
    }
    ChunkSave[] SaveChunks()
    {
        ChunkSave[] chunkSave = new ChunkSave[MyGrid.chunks.Count];
        for (int i = 0; i < MyGrid.chunks.Count; i++)
        {
            chunkSave[i] = MyGrid.chunks[i].Save() as ChunkSave;
        }
        return chunkSave;
    }
    VeinSave[] SaveVeins()
    {
        VeinSave[] veinSave = new VeinSave[MyGrid.veins.Count];
        for (int i = 0; i < MyGrid.veins.Count; i++)
        {
            veinSave[i] = MyGrid.veins[i].Save() as VeinSave;
        }
        return veinSave;
    }
    //------Game State------\\
    GameStateSave SaveGameState(bool autoSave)
    {
        GameStateSave gameState = new();
        gameState.priorities = SceneRefs.JobQueue.priority;
        SceneRefs.Tick.Save(gameState);
        gameState.autoSave = autoSave;
        return gameState;
    } */

    void WriteSave(string path, JsonSerializer jsonSerializer, object data)
    {
        StreamWriter writer = null;
        JsonTextWriter jsonWriter = null;
        try
        {
            writer = new StreamWriter(path);
            jsonWriter = new(writer);
            jsonSerializer.Serialize(jsonWriter, data);
            jsonWriter.Close();
        }
        catch (Exception e)
        {
            Debug.LogError(e);
            if (writer != null)
                writer.Dispose();
            if (jsonWriter != null && jsonWriter.WriteState != WriteState.Closed)
                jsonWriter.Close();
        }
    }
    #endregion
}
