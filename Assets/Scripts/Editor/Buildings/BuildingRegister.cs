using Assets.Scripts.Editor.Buildings.CommonColumns;
using Assets.Scripts.Editor.Buildings.SpecialColumns;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace EditorWindows.Windows
{
    public class BuildingRegister : DataGridWindow<BuildCategWrapper, BuildingWrapper>
    {
        public const string BUILDING_PATH = "Assets/Game Data/Buildings/";
        public const string BUILD_NAME = "/building.prefab";
        public const string TEX_NAME = "/texture.png";

        SpecialColumns specialColumns;
        CommonColumns commonColumns;

        [MenuItem("Custom Editors/Building register %g", priority = 14)]
        public static void Open()
        {
            BuildingRegister wnd = GetWindow<BuildingRegister>();
            wnd.titleContent = new("Building Register");
            wnd.minSize = new(800, 400);
        }

        #region Overrides
        protected override void CreateGUI()
        {
            Holder = AssetDatabase.LoadAssetAtPath<BuildingData>(BuildingData.EDITOR_PATH);
            serializedHolder = new(Holder);

            #region Grid
            base.CreateGUI();
            #endregion

            categorySelector.index = 0;
        }

        private void OnDestroy()
        {
            if (SelectedCategory != null)
            {
                SelectedCategory.columnStates = new();
                for (int i = 0; i < dataGrid.columns.Count; i++)
                {
                    SelectedCategory.columnStates.Add(dataGrid.columns[i].visible);
                }
                EditorUtility.SetDirty((BuildingData)Holder);
            }
        }

        #region Category Switching
        protected override bool LoadCategData(int index)
        {
            //Settings = AddressableAssetSettingsDefaultObject.Settings;
            bool boo = base.LoadCategData(index);
            if (boo)
            {
                dataGrid.BindProperty(serializedEntries);

                for (int i = 0; i < SelectedCategory.columnStates?.Count; i++)
                    dataGrid.columns[i].visible = SelectedCategory.columnStates[i];
                ///rebindButton.enabledSelf = true;
            }
            else
            {
                SelectedCategory = new BuildCategWrapper();
                SelectedCategory.Objects = new();
                //rebindButton.enabledSelf = false;
            }
            return boo;
        }

        #endregion
        #endregion


        #region Columns
        protected override void CreateColumns()
        {
            base.CreateColumns();

            commonColumns = new(dataGrid, this);
            commonColumns.CreateColumns();


            specialColumns = new SpecialColumns(dataGrid, this);
            specialColumns.CreateColumns();
        }

        #endregion
    }
}