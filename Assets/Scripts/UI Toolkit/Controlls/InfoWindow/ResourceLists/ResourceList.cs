using Outposts;
using System;
using System.Collections.Generic;
using Unity.Properties;
using UnityEngine;
using UnityEngine.UIElements;


namespace InfoWindowElements
{
    public class UIRes : UIResource
    {
        public UIRes(int _ammount) : base(_ammount)
        {
        }

        public UIRes(int _ammount, ResourceType _type) : base(_ammount, _type)
        {
        }
    }

    /// <summary>Parsed data used directly for displaying.<br/>
    /// Parsed using binding convertors.</summary>
    public class UIResource
    {
        /// <summary>Resource ammount.</summary>
        public int ammount;
        /// <summary>Resource type.</summary>
        public ResourceType type;

        /// <summary>
        /// For resources.
        /// </summary>
        /// <param name="_ammount"></param>
        /// <param name="_type"></param>
        public UIResource(int _ammount, ResourceType _type)
        {
            ammount = _ammount;
            type = _type;
        }

        /// <summary>
        /// For money.
        /// </summary>
        /// <param name="_ammount"></param>
        public UIResource(int _ammount)
        {
            ammount = _ammount;
            type = ResFluidTypes.None;
        }
    }

    /// <summary>
    /// Creates a simple list with one item for each resource type. <br/>
    /// Can hide empty ones.
    /// </summary>
    [UxmlElement("Resource-List")]
    public partial class ResourceList : ListView, IUIElement
    {
        #region Properties
        /// <summary>Binding link(_itemSource)</summary>
        [CreateProperty]
        protected List<UIResource> resources
        {
            get { return (List<UIResource>)itemsSource; }
            set
            {
                itemsSource = value;
                Rebuild();
            }
        }

        #endregion

        #region Variables
        /// <summary>Display as x/y or x (y).</summary>
        [UxmlAttribute] public bool cost;

        /// <summary>If disabled hides resources with 0.</summary>
        [UxmlAttribute] public bool showEmpty = false;

        [UxmlAttribute] public float scale = 1;
        [UxmlAttribute] public int verticalPadding = 2;
        [UxmlAttribute] public int leftPadding = 10;
        #endregion

        #region Constructors
        public ResourceList()
        {
            Create();
            virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight;
        }
        public ResourceList(float _scale = 1, string _name = "name")
        {
            Create();
            name = _name;
            scale = _scale;
        }

        void Create()
        {
            itemsSource = new List<UIResource>();
            //focusable = false;

            makeItem = MakeItem;
            bindItem = BindItem;
            destroyItem = DestroyItem;
            makeNoneElement = MakeNoneElement;

            style.flexGrow = 1;
            selectionType = SelectionType.None;
            reorderable = false;
            virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight;
        }
        #endregion

        #region Item Actions
        /// <summary>
        /// Customizible function for instantiating items.
        /// </summary>
        /// <returns>The instantiated item.</returns>
        protected virtual VisualElement MakeItem()
            => new ResourceListElem(scale);

        /// <summary>
        /// Customizible function for binding data to items.
        /// </summary>
        /// <param name="el">Element to bind to.</param>
        /// <param name="i">Index of the element.</param>
        protected virtual void BindItem(VisualElement el, int i)
        {

            el.RemoveFromClassList("unity-collection-view__item");

            (el as ResourceListElem).SetTextIcon(ConvertString((UIResource)itemsSource[i]), ((UIResource)itemsSource[i]).type);
        }

        protected virtual void DestroyItem(VisualElement el)
        {
            (el as ResourceListElem).icon.UnregisterLocalMenu();// LocalMenuController.UnregisterMouseEvents();
        }


        /// <summary>
        /// Customizible function for creating the empty element.
        /// </summary>
        /// <returns>Created none element.</returns>
        protected virtual VisualElement MakeNoneElement()
        {
            Label l = new Label($"Empty"); // Free {(itemsSource != null ? itemsSource.Count : 0)}
            l.style.marginBottom = 0;
            l.style.marginTop = 0;
            l.style.marginLeft = 0;
            l.style.marginRight = 0;

            l.style.paddingBottom = 0;
            l.style.paddingTop = 0;
            l.style.paddingLeft = 0;
            l.style.paddingRight = 0;


            l.AddToClassList("unity-list-view__empty-label");
            return l;
        }
        #endregion

        public virtual void Open(object data)
        {
            DataBinding binding;
            switch (data)
            {
                case NeedSourceProduction prod:
                    if (prod.StoredFluids.Sum() > 0)
                    {
                        binding = BindingUtil.CreateBinding(nameof(NeedSourceProduction.StoredFluids));
                        binding.sourceToUiConverters.AddConverter((ref CapacityResource stored) => ToUIRes(stored));
                    }
                    else
                    {
                        binding = BindingUtil.CreateBinding(nameof(NeedSourceProduction.LocalRes));
                        binding.sourceToUiConverters.AddConverter((ref StorageResource stored) => ToUIRes(stored));
                    }
                    InfoWindow.Window.RegisterTempBinding(new(this, "resources"), binding, data);
                    break;
                case StorageObject:
                    binding = BindingUtil.CreateBinding(nameof(StorageObject.LocalRes));
                    binding.sourceToUiConverters.AddConverter((ref StorageResource stored) => ToUIRes(stored));
                    InfoWindow.Window.RegisterTempBinding(new(this, "resources"), binding, data);
                    break;
                case Rock:
                    if (((Rock)data).rockYield != null)
                    {
                        binding = BindingUtil.CreateBinding(nameof(Rock.rockYield));
                        binding.sourceToUiConverters.AddConverter((ref Resource yeild) => ToUIRes(yeild));
                        InfoWindow.Window.RegisterTempBinding(new(this, "resources"), binding, data);
                    }
                    else
                    {
                        resources = new();
                    }
                    break;
                case Human:
                    binding = BindingUtil.CreateBinding(nameof(Human.Inventory));
                    binding.sourceToUiConverters.AddConverter((ref CapacityResource inventory) => ToUIRes(inventory));
                    InfoWindow.Window.RegisterTempBinding(new(this, "resources"), binding, data);
                    break;
                case Vein:
                    binding = BindingUtil.CreateBinding(nameof(Vein.Storing));
                    binding.sourceToUiConverters.AddConverter((ref Resource stored) => ToUIRes(stored));
                    InfoWindow.Window.RegisterTempBinding(new(this, "resources"), binding, data);
                    break;
                case Outpost outpost:
                    if (cost)
                        SetResWithoutBinding(outpost.production);
                    else
                        SetResWithoutBinding(outpost.storedResources);
                    return;
                case MoneyResource res:
                    SetResWithoutBinding(res);
                    return;
                default:

                    Debug.LogError(new NotImplementedException());
                    return;
            }
        }

        #region Convertors
        /// <summary>
        /// Splits and parses <paramref name="storage"/> by each each <see cref="Resource"/>.
        /// </summary>
        /// <param name="storage">Resources from the datasource.</param>
        /// <returns></returns>
        protected virtual List<UIResource> ToUIRes(Resource storage)
        {
            List<UIResource> res = new();
            for (int i = 0; i < storage.types.Count; i++)
            {
                if (showEmpty || storage.ammounts[i] > 0)
                    res.Add(new(storage.ammounts[i], storage.types[i]));
            }
            return res;
        }


        protected virtual void SetResWithoutBinding(Resource res)
        {
            List<UIResource> temp = new List<UIResource>();
            temp = ToUIRes(res);
            if (res is MoneyResource money && money.Money > 0)
                temp.Insert(0, new UIResource(money.Money.currentValue));
            resources = temp;
        }

        /// <summary>
        /// Basic string parser.
        /// </summary>
        /// <param name="resource">What to parse</param>
        /// <returns>Just the resource ammount.</returns>
        protected virtual string ConvertString(UIResource resource)
        {
            return $"{resource.ammount}";
        }
        #endregion
    }
}
