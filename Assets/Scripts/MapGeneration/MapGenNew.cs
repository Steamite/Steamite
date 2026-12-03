using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New;
using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.Paths;
using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.World.Buildings;
using Assets.Scripts.Systems.Buildings;
using Grid.New;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using Random = Unity.Mathematics.Random;


[Serializable]
struct GridSizes
{
    public int[] sizes;
    [NonSerialized] public int[] offsets;
}

/// <summary>Class generating new maps.</summary>
public class MapGenNew : MonoBehaviour
{
    #region Variables
    /// <summary>Determines the richness of the each node richness.</summary>
    [Header("Generation Parameters")][SerializeField] int veinRichness = 1;
    /// <summary>Number of nodes in each vein.</summary>
    [SerializeField] int veinSize = 1;
    /// <summary>Number of veins.</summary>
    [SerializeField] int veinCount = 1;
    /// <summary>Random seed for the random generator.</summary>
    [SerializeField] int randomSeed;
    /// <summary>Seed containing all generation parameters.</summary>
    [SerializeField] string seed = "";

    /// <summary>Minimal to remove chance.</summary>
    [Header("NEG SPIRAL")][SerializeField] int minToRemove = 2;
    /// <summary>Maximal to remove chance.</summary>
    [SerializeField] int maxToRemove = 25;

    /// <summary>Minimal to add chance.</summary>
    [Header("POS SPIRAL")][SerializeField] int minToAdd = 1;
    /// <summary>Maximal to add chance.</summary>
    [SerializeField] int maxToAdd = 6;

    [Header("Map params")][SerializeField] GridSizes[] _levelDim;

    /// <summary>Chosen size of grid./summary>
    GridSizes levelDimensions;

    int largestDimension;
    int largestDimensionScaled;


    [Header("Buildings")]
    [SerializeField] BuildingData buildingData;

    /// <summary>List of resources that are posible to spawn./summary>
    [Header("Resource data")]
    [SerializeField] public List<MinableRes> minableResources;

    [SerializeField] ElevatorNew elevator;
    [SerializeField] float holeTreshold;


    Random random;
    #endregion


    public async Awaitable<WorldSaveNew> Generate(string _seed)
    {
        buildingData.Init();
        await Awaitable.BackgroundThreadAsync();
        seed = _seed;
        ParseInput();

        int levelCount = levelDimensions.sizes.Length;

        largestDimension = levelDimensions.sizes.Max();
        levelDimensions.offsets = new int[levelDimensions.sizes.Length];

        for (int i = 0; i < levelDimensions.offsets.Length; i++)
        {
            levelDimensions.offsets[i] = (largestDimension - levelDimensions.sizes[i]) / 2;
        }

        int chunkSize = LevelComponent.CHUNK_DIMENSIONS;

        largestDimensionScaled = largestDimension * chunkSize;
        int gridSize = largestDimensionScaled * largestDimensionScaled;

        // path data for the whole world
        NativeArray<byte> pathRegions = new(gridSize * levelCount, Allocator.Persistent);
        NativeBitArray regions = new(byte.MaxValue, Allocator.Persistent);
        for (int i = 0; i < regions.Length; i++)
        {
            regions.SetBits(0, false, byte.MaxValue);
        }


        NativeArray<short> path = new(gridSize * levelCount, Allocator.Persistent);

        NativeArray<int> offsets = new NativeArray<int>(6, Allocator.Persistent);

        offsets[0] = -1;
        offsets[1] = -largestDimensionScaled;
        offsets[2] = 1;
        offsets[3] = largestDimensionScaled;
        offsets[4] = -gridSize;
        offsets[5] = gridSize;

        WorldComponent worldComponent = new()
        {
            regions = pathRegions,
            availableRegions = regions,
            path = path,
            largestGridSize = gridSize,
            LargestLevelDimensionScaled = largestDimensionScaled,
            offsets = offsets,
        };

        NativeArray<LevelComponent> levelArray = new NativeArray<LevelComponent>(levelCount, Allocator.Persistent);
        NativeArray<OverlayComponent> overlays = new NativeArray<OverlayComponent>(levelCount, Allocator.Persistent);

        BuildsAndChunksSaveNew buildsAndChunksSaveNew;
        try
        {
            await CreateLevels(worldComponent, levelArray, overlays);

            buildsAndChunksSaveNew = CreateBuildings(chunkSize, ref worldComponent, levelArray, ref overlays);
            CreateRegions(ref worldComponent, ref levelArray);
        }
        catch (Exception e)
        {
            if (levelArray.IsCreated)
            {
                foreach (var level in levelArray)
                    level.Dispose();
                levelArray.Dispose();
            }
            Debug.LogError(e);
            return default;
        }


        await Awaitable.MainThreadAsync();

        return new()
        {
            world = worldComponent,
            levels = levelArray,
            overlays = overlays,
            objectsSave = buildsAndChunksSaveNew
        };
    }

    private static void CreateRegions(ref WorldComponent worldComponent, ref NativeArray<LevelComponent> levelArray)
    {
        for (int i = 0; i < levelArray.Length; i++)
        {
            RegionChanges.InitFill(i, ref worldComponent, levelArray);
        }
    }

    BuildsAndChunksSaveNew CreateBuildings(int chunkSize, ref WorldComponent worldComponent, NativeArray<LevelComponent> levelArray, ref NativeArray<OverlayComponent> overlays)
    {
        List<BuildingWrapper> wrappers = buildingData.FlatWrappers;

        //ElevatorNew save = elevator;
        //save.CreateMainElevator(centerPos);
        
        int _width = levelDimensions.sizes[0] * chunkSize;
        int centerPos = (_width / 2) - 1;


        List<ConstructionInventory> storageInventory = wrappers[2].FillCost(true).ToList();


        List<BuildingSaveData> buildings = new List<BuildingSaveData>();
        buildings.Add(TestBuilding(centerPos, 0, storageInventory));

        int2 constructionPos = new(centerPos, centerPos - 10);
        buildings.Add(TestConstruction(constructionPos, 0, 2, wrappers, true, 2));

        constructionPos.x += 10;
        buildings.Add(TestConstruction(constructionPos, 0, 2, wrappers, false, 2));


        _width = levelDimensions.sizes[1] * chunkSize;
        centerPos = (_width / 2) - 1;
        buildings.Add(TestBuilding(centerPos, 1, storageInventory));

        BuildsAndChunksSaveNew buildsAndChunksSaveNew = new()
        {
            buildings = buildings,
            chunks = new ChunkSave[0]
        };

        for (int i = 0; i < buildings.Count; i++)
        {
            var b = buildings[i];
            NativeList<int> points = new NativeList<int>(10, Allocator.TempJob);
            BuildingChanges.MarkTiles(
                wrappers[b.data.meshIndex].blueprint,
                b.data.encodedLocalPosition,
                i,
                ref worldComponent,
                in levelArray,
                ref overlays,
                ref points,
                false);

            b.entryPoints = new();
            foreach (var item in points)
            {
                b.entryPoints.Add(item);
            }

            buildings[i] = b;

            points.Dispose();
        }

        return buildsAndChunksSaveNew;
    }

    BuildingSaveData TestBuilding(int _centerPos, int level, List<ConstructionInventory> inventory, bool isInConstruction = false, int rot = 0)
    {
        return new BuildingSaveData(
            new BuildingRenderData()
            {
                encodedLocalPosition = Recalculation.BuildingPosFromPos(_centerPos, level, rot),
                meshIndex = 2,
            },
            inventory,
            isInConstruction);
    }

    BuildingSaveData TestConstruction(int2 position, int level, short meshIndex, List<BuildingWrapper> wrappers, bool fill, int rot = 0)
    {
        return new BuildingSaveData(
            new BuildingRenderData()
            {
                encodedLocalPosition = Recalculation.BuildingPosFromPos(position, level, rot),
                meshIndex = meshIndex,
            },
            // test without searching for resources
            wrappers[meshIndex].FillCost(fill).ToList(),
            true);
    }



    async Awaitable CreateLevels(WorldComponent worldComponent, NativeArray<LevelComponent> levelArray, NativeArray<OverlayComponent> componentArray)
    {
        for (int i = 0; i < levelArray.Length; i++)
        {
            int levelDim = levelDimensions.sizes[i];
            int currentLevelDimScaled = levelDim * LevelComponent.CHUNK_DIMENSIONS;

            int levelOffset = levelDimensions.offsets[i];
            int currentOffsetScaled = levelOffset * LevelComponent.CHUNK_DIMENSIONS;

            int scaledSize = currentLevelDimScaled * currentLevelDimScaled;
            int chunkCount = levelDim * levelDim;

            NativeArray<LevelGridTile> grid = new(scaledSize, Allocator.Persistent);
            LevelComponent level = new()
            {
                chunkCount = chunkCount,
                dimensions = levelDim,
                dimensionsScaled = currentLevelDimScaled,
                offsets = levelOffset,
                offsetsScaled = currentOffsetScaled,
                dirtyChunks = new NativeBitArray(chunkCount, Allocator.Persistent),
                renderGrid = grid,
            };

            levelArray[i] = level;

            OverlayComponent overlay = new()
            {
                markedTilesGrid = new NativeBitArray(worldComponent.largestGridSize, Allocator.Persistent),
                overlayGrid = new NativeArray<OverlayData>(worldComponent.largestGridSize, Allocator.Persistent)
            };
            componentArray[i] = overlay;
        }
        for (int levelIndex = 0; levelIndex < levelArray.Length; levelIndex++)
        {
            CreateGrid(ref worldComponent, in levelArray, levelIndex);
        }
    }



    /// <summary>Extracts parameters from the <see cref="seed"/>.</summary>
    void ParseInput()
    {
        // Input preformating
        bool add = seed.Length < 8;
        while (seed.Length != 8)
        {
            if (add)
            {
                seed += "8";
            }
            else
            {
                seed = seed.Remove(seed.Length - 1);
            }
        }
        seed = seed.ToUpper();

        levelDimensions = _levelDim[MyMath.HexToDec("" + seed[0]) % 3];
        veinRichness = MyMath.HexToDec("" + seed[1]) % 3;
        veinSize = MyMath.HexToDec("" + seed[2]) % 3;
        veinCount = MyMath.HexToDec("" + seed[3]) % 3;
        randomSeed = MyMath.HexToDec("" + seed[4] + seed[5] + seed[6] + seed[7]);

        random = new((uint)randomSeed);
    }


    int center;
    int minPos;
    int maxPos;

    const int SCAN_RANGE = 2;
    /// <summary>Generates topology of a level.</summary>
    void CreateGrid(
        ref WorldComponent worldComponent, 
        in NativeArray<LevelComponent> levelArray, 
        int levelIndex)
    {
        LevelComponent level = levelArray[levelIndex];
        int x = 0;
        int y = 0;

        int centerRadius = 5;

        int levelDimScaled = level.dimensionsScaled;
        int size = level.renderGrid.Length;

        center = levelDimScaled / 2;
        minPos = center - centerRadius;
        maxPos = center + centerRadius;

        float div = (float)levelDimScaled;
        for (int i = 0; i < size; i++)
        {
            if (x == 0 || y == 0 || x > (levelDimScaled - 2) || y > (levelDimScaled - 2))
            {
                // keep outside wall
            }
            else if (x > minPos && x < maxPos && y > minPos && y < maxPos)
            {
                WorldChanges.SetTileCreate(i, levelIndex, LevelGridTile.Road, ref worldComponent, in levelArray);
            }
            else
            {
                if (Mathf.PerlinNoise(x / div, y / div) < holeTreshold)
                    WorldChanges.SetTileCreate(i, levelIndex, LevelGridTile.Road, ref worldComponent, in levelArray);
                else
                    WorldChanges.SetTileCreate(i, levelIndex, LevelGridTile.Wall((half)10f), ref worldComponent, in levelArray);
            }

            x++;
            if (x == levelDimScaled)
            {
                x = 0;
                y++;
            }
        }

        for (int i = 0; i < minableResources.Count; i++)
        {
            int maxVeins = minableResources[i].count[levelIndex].Value(veinCount, ref random);
            for (int j = 0; j < maxVeins; j++)
            {
                SpiralVein(minableResources[i], levelIndex, ref worldComponent, in levelArray);
            }
        }
    }

    /// <summary>
    /// Creates a resource vein.
    /// </summary>
    /// <param name="minable">Sets the parameters of the vein.</param>
    void SpiralVein(MinableRes minable, int levelIndex, ref WorldComponent worldComponent, in NativeArray<LevelComponent> levelArray)
    {
        int pos, x, z;
        /*do
        {*/
        int dimScaled = levelArray[levelIndex].dimensionsScaled;
        x = random.NextInt(1, dimScaled);
        z = random.NextInt(1, dimScaled);
        /*pos = z * dimScaled + x;
        }
        while (!CanPlace(pos, x, z));*/
        int _veinSize = minable.size[levelIndex].Value(veinSize, ref random);

        while (_veinSize > 0)
            AddTiles(ref _veinSize, minable, x, z + 1, levelIndex, ref worldComponent, in levelArray);
    }

    /// <summary>
    /// Starts a series of placing.
    /// </summary>
    /// <param name="numberOfTiles">Number of tiles that are to be placed.</param>
    /// <param name="minable">Vein parameters.</param>
    /// <param name="x">Position to start.</param>
    /// <param name="z">Position to start</param>
    void AddTiles(ref int numberOfTiles, MinableRes minable, int x, int z, int levelIndex, ref WorldComponent worldComponent, in NativeArray<LevelComponent> levelArray)
    {
        int maxX = 0;
        int maxY = 1;
        int rockChance = 100;

        int lastnum = numberOfTiles;
        while (rockChance > 10 && numberOfTiles > 0 && maxX < 15 && maxY < 15)
        {
            maxY++;
            if (SpiralRow(ref x, ref z, maxY, ref rockChance, ref numberOfTiles, false, -1, minable, levelIndex, ref worldComponent, in levelArray))
                break;
            maxX++;
            if (SpiralRow(ref x, ref z, maxX, ref rockChance, ref numberOfTiles, true, 1,   minable, levelIndex, ref worldComponent, in levelArray))
                break;
            if (SpiralRow(ref x, ref z, maxY, ref rockChance, ref numberOfTiles, false, 1,  minable, levelIndex, ref worldComponent, in levelArray))
                break;
            if (SpiralRow(ref x, ref z, maxX, ref rockChance, ref numberOfTiles, true, -1,  minable, levelIndex, ref worldComponent, in levelArray))
                break;
            if (lastnum == numberOfTiles)
                numberOfTiles = 0;
        }
    }

    /// <summary>
    /// Creates a serie for tiles.
    /// </summary>
    /// <param name="x"></param>
    /// <param name="y"></param>
    /// <param name="maxCord">Max Offset</param>
    /// <param name="rockChance">Chance for placing the tile.</param>
    /// <param name="numberOfTiles"><inheritdoc cref="AddTiles(ref int, MinableRes, int, int)"  path="/param[@name='numberOfTiles']"/></param>
    /// <param name="changeX">horizontal/vertical placement</param>
    /// <param name="mod">Value direction</param>
    /// <param name="minable"><inheritdoc cref="AddTiles(ref int, MinableRes, int, int)"  path="/param[@name='minable']"/></param>
    /// <returns></returns>
    bool SpiralRow(
        ref int x, 
        ref int y, 
        int maxCord, 
        ref int rockChance, 
        ref int numberOfTiles, 
        bool changeX, 
        int mod, 
        MinableRes minable,
        int levelIndex,
        ref WorldComponent worldComponent,
        in NativeArray<LevelComponent> levelArray)
    {
        int dimScaled = levelArray[levelIndex].dimensionsScaled;
        for (int i = 0; i < maxCord; i++)
        {
            int rand = random.NextInt(1, 101);
            if (rand < rockChance)
            {
                if (changeX)
                    x += mod;
                else
                    y += mod;

                if (InBounds(x, y, dimScaled))
                {
                    int pos = y * dimScaled + x;
                    WorldChanges.SetTileCreate(pos, levelIndex, 
                        LevelGridTile.Wall(
                            (minable.resource.id & 0x1F) << 5,
                            minable.richness[levelIndex].Value(veinRichness, ref random),
                            (half)10),
                        ref worldComponent,
                        in levelArray);
                    //map[pos] = ;
                    numberOfTiles--;
                    if (numberOfTiles <= 0)
                        return true;
                    rockChance -= random.NextInt(minToRemove, maxToRemove);
                    continue;
                    //}
                }
            }
            rockChance += random.NextInt(minToAdd, maxToAdd);
        }
        return false;
    }

    /// <summary>
    /// Checks if the place is free for placing.
    /// </summary>
    /// <param name="x"></param>
    /// <param name="y"></param>
    /// <returns></returns>
    bool CanPlace(int index, int x, int y, NativeArray<LevelGridTile> map)
    {
        if (map[index].Type == 1)
        {
            if (!((x > minPos && x < maxPos) && (y > minPos && y < maxPos)))
                return true;
        }
        return false;
    }
    bool InBounds(int x, int y, int dimScaled)
    {
        return (x > 1 && x < dimScaled - 1 && y > 1 && y < dimScaled - 1);
    }

    /*
    #region Integrity
    void PerlinNoise(int level)
    {
        float randomX = Random.Range(-500f, 500f);
        float randomY = Random.Range(-500f, 500f);
        for (int x = 0; x < levelDimScaled; x++)
        {
            for (int y = 0; y < levelDimScaled; y++)
            {
                bool changeColor = false;
                if (map[x, y] == null)
                {
                    changeColor = true;
                    if (CanPlace(x, y))
                        map[x, y] = new();
                    else
                        continue;
                }
                float f = CalculateRockIntegrity(
                    level,
                    Mathf.PerlinNoise(randomX + x / (float)gridSize, randomY + y / (float)gridSize));

                map[x, y].hardness += Mathf.RoundToInt(f);

                if (changeColor)
                    map[x, y].color = new();
            }
        }
    }
    float CalculateRockIntegrity(int level, float f)
    {
        switch (level)
        {
            case 0:
                f = Mathf.Clamp(f, 0, 0.39f);
                break;
            case 1:
                f = Mathf.Clamp(f, 0.2f, 0.59f);
                break;
            case 2:
                f = Mathf.Clamp(f, 0.4f, 0.79f);
                break;
            case 3:
                f = Mathf.Clamp(f, 0.6f, 0.99f);
                break;
            case 4:
                f = Mathf.Clamp(f, 0.7f, 1f);
                break;
        }

        f = f switch
        {
            < 0.2f => 1,
            < 0.4f => 3,
            < 0.6f => 5,
            < 0.8f => 10,
            _ => 15,
        };
        return f;
    }
    #endregion
    */
}
