using System;
using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New;
using Assets.Scripts.Base_Assembly.Data.Data_Classes.Grid.New.World.Buildings;
using Assets.Scripts.Systems.Buildings;
using Grid.New;
using Humans;
using JobFind;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Scripting.LifecycleManagement;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ModesNew
{
    /// <summary>Handles different control states for <see cref="GridTiles"/>.</summary>
    public enum ControlMode
    {
        /// <summary>Basic inspection mode.</summary>
        Nothing,
        /// <summary>Building deconstruction mode.</summary>
        Deconstruct,
        /// <summary>Rock digging mode.(If started on marked Rocks, unmarks insted)</summary>
        Dig,
        DigAdmin,
        /// <summary>Building placement mode.</summary>
        Build,
        Upgrade,

        Overlay
    }

    public enum MaterialType
    {
        All,
        Grid,
        Entities
    }
    public partial class MouseController : MonoBehaviour, IAfterLoad
    {
        GridTilesModeNew[] modes;
        public GridTilesModeNew activeMode;

        public BuildModeNew buildMode;

        public int activeModeIndex;

        public GridWorld world;
        MouseClicker mouseClicker;

        [SerializeField] float2 lastPos;

        [Header("Hover Temp Data")]
        public int2 hoverWorldPosition;
        public int hoverLocalIndex;
        public TileType hoverTileType;

        [NonSerialized] public int selectedHumanIndex;

        Plane top;
        public bool isForcedUpdate = true;



        readonly int _HoverKey = Shader.PropertyToID("_Hover");
        readonly int _SelectKey = Shader.PropertyToID("_Select");

        /// <summary>
        /// Grid, Building, Human, ....
        /// </summary>
        [SerializeField] Material[] materials;
        [SerializeField] Material gridMaterial;
        [Header("Clicked Data")]
        //public int clickedType;
        public int clickedIndex;

        public void AfterLoad()
        {
            hoverWorldPosition = -1;
            hoverLocalIndex = -1;
            hoverTileType = default;

            modes = new GridTilesModeNew[transform.childCount];
            for (int i = 0; i < transform.childCount; i++)
            {
                if (!transform.GetChild(i).TryGetComponent(out modes[i]))
                    continue;
                modes[i].InitMode(this);
            }
            world = SceneRefs.World;

            buildMode = (BuildModeNew)modes[(int)ControlMode.Build];

            activeModeIndex = 0;
            activeMode = modes[0];

            mouseClicker = GetComponent<MouseClicker>();
            mouseClicker.Init(this);

            top = new(Vector3.up, new Vector3(0, WConfig.TopHeight, 0));

            ClearHoverMaterial();
            ClearSelectMaterial();
        }

        [NoAutoStaticsCleanup] static float2 maxDim = new(1920, 1080);

        float distance;
        Ray ray;
        public void Update()
        {
            if (obscured)
                return;
            
            // maybe move to avoid querrying each frame
            maxDim.x = Screen.width;
            maxDim.y = Screen.height;

            TestMouse();
        }

        void TestMouse()
        {
            Vector2 mousePos = math.clamp(
                Mouse.current.position.value,
                0,
                maxDim);
            if (!isForcedUpdate &&
                GameTime.ScaleTime == 0 &&
                Mathf.Approximately(mousePos.x, lastPos.x) &&
                Mathf.Approximately(mousePos.y, lastPos.y))
                return;

            lastPos = mousePos;
            isForcedUpdate = false;

            ray = Camera.main.ScreenPointToRay(mousePos);

            if (!top.Raycast(ray, out distance))
                return;

            RefreshHover();
        }

        public void RefreshHover()
        {
            ray = Camera.main.ScreenPointToRay((Vector2)lastPos);

            activeMode.MouseTrack(WConfig.TopHeight, ray);
        }


        public void SetGridHoverColor(int2 pos, Color c, TileType hoverType, int hoverIndex, float mod = 0)
        {
            ClearHoverMaterial(MaterialType.Entities);

            gridMaterial.SetVector("_HoverRange", new(0.5f + mod, 0.5f + mod));
            gridMaterial.SetVector("_HoverPosition", new Vector3(pos.x + 0.5f, 0, pos.y + 0.5f));
            gridMaterial.SetColor("_HoverColor", c);


            hoverWorldPosition = pos;
            hoverTileType = hoverType;
            hoverLocalIndex = hoverIndex;
        }

        void SetEntityHighlight(float renderIndex, float type, bool hover)
        {
            if (hover)
            {
                ClearHoverMaterial(MaterialType.Grid);
                Shader.SetGlobalVector(_HoverKey, new(renderIndex, type));
            }
            else
            {
                ClearSelectMaterial(MaterialType.Grid);
                Shader.SetGlobalVector(_SelectKey, new(renderIndex, type));
            }
        }

        public void SetBuildingHighligh(int2 pos, bool hover, int buildingIndex, Color color = default)
        {
            if (buildingIndex == -1)
                return;
            
            int renderIndex = SceneRefs.World.WorldBuildings.buildings[buildingIndex].renderIndex;

            SetEntityHighlight(renderIndex, 1, hover);

            if (hover)
            {
                hoverWorldPosition = pos;
                hoverTileType = TileType.Building;
                hoverLocalIndex = buildingIndex;
            }
            else
            {
                hoverWorldPosition = pos;
            }
        }

        public void SetChunkHighlight(float instanceId, bool hover, int2 pos)
        {
            hoverWorldPosition = pos;
            SetEntityHighlight(instanceId, 2, hover);
        }

        public void SetHumanHighlight(float instanceId, int entityId, bool hover, int2 worldPos)
        {
            hoverWorldPosition = worldPos;
            SetEntityHighlight(instanceId, 3, hover);
            selectedHumanIndex = entityId;
        }

        /// <summary>
        /// Grid
        /// </summary>
        /// <param name="pos"></param>
        /// <param name="color"></param>
        /// <param name="mod"></param>
        public void SetGridSelectColor(int2 pos, Color color, bool isRock)
        {
            float offset = 0.0001f * (isRock ? 1 : -1);
            ClearSelectMaterial(MaterialType.Entities);
            gridMaterial.SetVector("_SelectionRange", new(0.5f + offset, 0.5f + offset));
            gridMaterial.SetVector("_SelectionPosition", new Vector3(pos.x + 0.5f, 0, pos.y + 0.5f));
            gridMaterial.SetColor("_SelectionColor", color);

            hoverWorldPosition = pos;
        }

        public void ClearHoverMaterial(MaterialType typeToClear = MaterialType.All)
        {
            if (typeToClear == MaterialType.All || typeToClear == MaterialType.Grid)
                materials[0].SetVector("_HoverRange", default);

            if (typeToClear == MaterialType.All || typeToClear == MaterialType.Entities)
                Shader.SetGlobalVector(_HoverKey, new(-1, -1));
        }

        void ClearSelectMaterial(MaterialType typeToClear = MaterialType.All)
        {
            selectedHumanIndex = -1;
            if (typeToClear == MaterialType.All || typeToClear == MaterialType.Grid)
                materials[0].SetVector("_SelectionRange", default);

            if (typeToClear == MaterialType.All || typeToClear == MaterialType.Entities)
            {
                Shader.SetGlobalVector(_SelectKey, new(-1, -1));
            }
        }

        public void MouseDown()
        {
            if (obscured)
                return;
            activeMode.DownObject();
        }

        public void MouseUp()
        {
            activeMode.UpObject();
        }

        public void BreakAction()
        {
            if (obscured)
                return;

            /*if (multiSelect.Break())
            {*/
            ChangeSelMode(ControlMode.Nothing);
            //activeMode.EnterObject(hoverTileType, hoverMousePosition);

            //Drag = false;
            //}
        }


        bool inChange = false;

        /// <summary>
        /// Changes the current tool mod, and manages transitions betwean them.
        /// </summary>
        /// <param name="mode"></param>
        public void ChangeSelMode(ControlMode mode)
        {
            if (inChange)
                return;

            inChange = true;
            int i = (int)mode;

            InfoWindowAdapter.Window.Close();

            if (i == activeModeIndex)
            {
                if (activeMode.ToggleMod)
                {
                    inChange = false;
                    ChangeSelMode(ControlMode.Nothing);
                }
                else
                    DeselectObjects();
            }
            else
            {
                activeMode.ExitMod();
    
                DeselectObjects();
                activeModeIndex = i;
                activeMode = modes[i];

                activeMode.EnterMod();
                
                RefreshHover();
            }
            inChange = false;
        }

        public void DeselectObjects()
        {
            ClearHoverMaterial();
            ClearSelectMaterial();
            //clickedType = -1;
            clickedIndex = -1;
        }

        public void ToggleMouse(bool handleGrid)
        {
            enabled = handleGrid;
            mouseClicker.enabled = handleGrid;
            if (handleGrid == false)
            {
                ClearHoverMaterial();
            }
        }

        public bool obscured = false;
        public void ObscureMouse(bool _obscure)
        {
            obscured = _obscure;
            if (_obscure == true)
            {
                ClearHoverMaterial();
            }
        }


        [SerializeField]
        uint damageAmmount = 4;
        public int2 clickedWorldPosition;


        [ContextMenu("DamageRock")]
        public void DamageClickedRock(TileType type, int localIndex)
        {
            if (type == TileType.Wall)
                world.DamageRock(localIndex, damageAmmount, world.CurrentLevelIndex);
            else if (type == TileType.Road)
                world.CreateWall(localIndex, world.CurrentLevelIndex);

            isForcedUpdate = true;
        }

        /*public void UpdateTileUI(int pos, int level)
        {
            // only mode one can select elements
            if (activeModeIndex != 0
                || level != SceneRefs.World.CurrentLevelIndex
                || pos != clickedIndex)
                return;

            ((NothingNew)modes[0]).RefreshDownedTile();
        }*/

        #region Shift
        public bool isShiftPressed;
        [SerializeField] InputAction shift;
        private void OnEnable()
        {
            shift.Enable();
            shift.performed += ShiftAction;
            shift.canceled += ShiftAction;
        }


        private void OnDisable()
        {
            shift.Disable();
            shift.performed -= ShiftAction;
            shift.canceled -= ShiftAction;
        }

        private void ShiftAction(InputAction.CallbackContext obj)
            => isShiftPressed = obj.performed;

        

        #endregion


        #region ForcedSelection
        public void ForcedHumanSelect(Entity human, bool moveCamera = true, bool openWindow = true)
        {
            var manager = World.DefaultGameObjectInjectionWorld.EntityManager;

            var index = manager.GetComponentData<EntitySelectionId>(human).Value;
            var pos = math.floor(manager.GetComponentData<PathfindComponent>(human).position);

            if(moveCamera)
                SceneRefs.CameraSceneMover.MoveToPosition(pos);

            if(openWindow)
                InfoWindowAdapter.Window.Open(human, InfoMode.Human);
                
            SetHumanHighlight(index, human.Index, false, new int2((int)pos.x, (int)pos.z));
        }

        public void ForcedBuildingSelect(Entity building, bool moveCamera = true, bool openWindow = true)
        {
            var manager = World.DefaultGameObjectInjectionWorld.EntityManager;

            int index = manager.GetComponentData<BuildingComponent>(building).listIndex;
            BuildingRenderData renderData = SceneRefs.World.WorldBuildings.buildings[index];
            int2 pos = Recalculation.WorldPosFromBuildingPos(renderData.encodedLocalPosition, out int level, out _); 
            pos += SceneRefs.World.levelArray[level].offsetsScaled;

            if(moveCamera)
                SceneRefs.CameraSceneMover.MoveToPosition(new(pos.x, level, pos.y));

            if(openWindow)
                InfoWindowAdapter.Window.Open(index, InfoMode.Building);

            SetBuildingHighligh(pos, false, index);
        }

        public void ForcedGridSelect(int localIndex, int level, bool moveCamera = true, bool openWindow = true)
        {
            var a = SceneRefs.World.levelArray[level];
            int2 worldPos = Recalculation.WorldPosFromLocalIndex(localIndex, a.offsetsScaled, a.dimensionsScaled);

            bool isRock = a.renderGrid[localIndex].TType == TileType.Wall;
            


            if(moveCamera)
                SceneRefs.CameraSceneMover.MoveToPosition(new(worldPos.x, level, worldPos.y));

            if(openWindow)
                InfoWindowAdapter.Window.Open(localIndex, isRock ? InfoMode.Rock : InfoMode.None);


            SetGridSelectColor(
                worldPos, 
                ((NothingNew)modes[0]).SelectionColor, 
                isRock);
        }

        public void ForcedChunkSelect(Entity target, bool moveCamera = true, bool openWindow = true)
        {
            var manager = World.DefaultGameObjectInjectionWorld.EntityManager;

            float index = manager.GetComponentData<EntitySelectionId>(target).Value;

            float3 pos = manager.GetComponentData<LocalTransform>(target).Position;
            
            int2 roundedPos = new((int)math.floor(pos.x), (int)math.floor(pos.z));

            pos.y = manager.GetComponentData<ChunkLevel>(target).levelIndex;
            if(moveCamera)
                SceneRefs.CameraSceneMover.MoveToPosition(pos);

            if(openWindow)
                InfoWindowAdapter.Window.Open(target, InfoMode.Chunk);

            SetChunkHighlight(index, false, roundedPos);
        }
        #endregion
    }
}
