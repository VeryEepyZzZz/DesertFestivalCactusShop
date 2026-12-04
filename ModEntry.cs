using System;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.ComponentModel.Design;
using System.Reflection;
using System.Security.Cryptography;
using System.Xml.Serialization;
using Force.DeepCloner;
using Microsoft.VisualBasic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Delegates;
using StardewValley.GameData.BigCraftables;
using StardewValley.GameData.Locations;
using StardewValley.GameData.Shops;
using StardewValley.Inventories;
using StardewValley.Locations;
using StardewValley.Menus;
using StardewValley.Objects;
using StardewValley.Objects.Trinkets;
using StardewValley.WorldMaps;
using xTile;
using xTile.Layers;
using xTile.ObjectModel;
using xTile.Tiles;

namespace DesertFestivalCactusShop;
    
internal class ModEntry : Mod
{
    public static IMonitor monitor = null!;

    public static IModHelper helper = null!;

    public ModConfig Config = null!;
    public static ModEntry Instance { get; private set; } = null!;
    public bool MailFlag { get; set; }
    public string CactusMail;

    public static List<Item> saveShopCactus;

    public bool ResetMap { get; set; } = false;

    public int x;
    public int y;
    public Layer layer = null!;

    public override void Entry(IModHelper helper)
    {
        Instance = this;

        helper.Events.GameLoop.GameLaunched += OnGameLaunched;
        helper.Events.GameLoop.SaveLoaded += OnSaveLoaded;
        helper.Events.GameLoop.DayStarted += OnDayStarted;
        helper.Events.Input.ButtonPressed += OnButtonPressed;
    }

    private void OnGameLaunched(object? sender,  EventArgs e)
    {
        var configMenu = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (configMenu == null)
        {
            Monitor.Log("GenericModConfigMenu not installed, skipping menu registry.");
            return;
        }

        Config = Helper.ReadConfig<ModConfig>();

        configMenu.Register(
            ModManifest,
            () => Config = new ModConfig(),
            () => Helper.WriteConfig<ModConfig>(Config)
        );

        string[] allowedCurrency = { "Gold", "Calico Eggs" };
        string[] tooltipOpts = { "None", "Numbered", "Components", "Both" };

        configMenu.AddTextOption(
            mod: this.ModManifest,
            name: () => "Currency Type",
            tooltip: () => "Choose which currency type the cactus shop accepts",
            getValue: () => this.Config.CurrencyType,
            setValue: value => this.Config.CurrencyType = value,
            allowedValues: allowedCurrency);

        configMenu.AddNumberOption(
            mod: this.ModManifest,
            name: () => "Currency Type",
            tooltip: () => "Choose which currency type the cactus shop accepts",
            getValue: () => this.Config.Price,
            setValue: value => this.Config.Price = value);

        configMenu.AddTextOption(
            mod: this.ModManifest,
            name: () => "Info For Collectors",
            tooltip: () => "Choose if you want additional information when hovering over the cacti in the shop." +
            "Numbered = Each cactus displays a unique number out of the total number of cacti, indexed from the bottom up" +
            "Components = Each cactus displays the index of the top, middle, and bottom sprite",
            getValue: () => this.Config.TooltipOption,
            setValue: value => this.Config.TooltipOption = value,
            allowedValues: tooltipOpts);
    }
    
    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        ResetMap = false;
        saveShopCactus = new();
        return;
    }
    
    
    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Game1.player.mailReceived.Contains(CactusMail)) return;

        MailFlag = true;

        Helper.Events.GameLoop.UpdateTicked -= OnUpdateTicked;

        DrawOverSign();

        return;
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        CactusMail = "Y" + Game1.year + "_Cactus";

        if (Utility.IsPassiveFestivalDay("DesertFestival"))
        {
            if (!Game1.player.mailReceived.Contains(CactusMail)) MailFlag = false;
            else
            {
                MailFlag = true;
                if (!ResetMap) DrawOverSign();
            }
        }
        if (!Utility.IsPassiveFestivalDay("DesertFestival") && ResetMap)
        {
            if (Game1.getLocationFromName("DesertFestival") is not DesertFestival festival) return;
            Map map = festival.Map;
            layer.Tiles[x, y] = new StaticTile(layer, map.GetTileSheet("desert-festival-text"), BlendMode.Alpha, 3);
            layer.Tiles[x + 1, y] = new StaticTile(layer, map.GetTileSheet("desert-festival-text"), BlendMode.Alpha, 4);
            ResetMap = false;
        }
        return;
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady || !e.Button.IsActionButton() || !Utility.IsPassiveFestivalOpen("DesertFestival")) return;

        if (Game1.currentLocation is not DesertFestival festival) return;

        Vector2 tile = Game1.player.GetGrabTile();

        if (festival.doesTileHaveProperty((int)tile.X, (int)tile.Y, "Action", "Buildings") != "DesertCactusMan") return;

        if (!MailFlag)
        {
            Helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
            return;
        }

        Helper.Input.Suppress(e.Button);

        Game1.activeClickableMenu = new CactusShopMenu(GetShopData());

        AddItemsToCactusShop();

        return;
    }

    public static void AddItemsToCactusShop()
    {
        if (Game1.activeClickableMenu is not CactusShopMenu shop) return;
        if (saveShopCactus.Count != 0)
        {
            int saleIndex = 0;
            foreach (Item cactusItem in saveShopCactus)
            {
                if (cactusItem is not RandomizedPlantFurniture cactus) return;
                if (shop.forSale[saleIndex] is not RandomizedPlantFurniture cactusForSale) return;

                cactusForSale.topIndex = cactus.topIndex;
                cactusForSale.middleIndex = cactus.middleIndex;
                cactusForSale.bottomIndex = cactus.bottomIndex;
                saleIndex++;
            }
        }
        else
        {
            saveShopCactus = new();
            foreach (Item cactus in shop.forSale)
            {
                saveShopCactus.Add(cactus);
            }
        }
        
        return;
    }

    public static ShopData GetShopData()
    {
        int price = -1;
        string? tradeItemId = null;
        int tradeItemAmount = 1;
        if (Instance.Config.CurrencyType == "Gold")
        {
            price = Instance.Config.Price;
        }
        else
        {
            tradeItemId = "CalicoEgg";
            tradeItemAmount = Instance.Config.Price;
        }

        List<ShopItemData> shopItems = new()
        {
            new() { Id = "Cactus1", ItemId = "(F)FreeCactus", Price = price, AvoidRepeat = false, TradeItemAmount = tradeItemAmount, TradeItemId = tradeItemId },
            new() { Id = "Cactus2", ItemId = "(F)FreeCactus", Price = price, AvoidRepeat = false, TradeItemAmount = tradeItemAmount, TradeItemId = tradeItemId },
            new() { Id = "Cactus3", ItemId = "(F)FreeCactus", Price = price, AvoidRepeat = false, TradeItemAmount = tradeItemAmount, TradeItemId = tradeItemId },
            new() { Id = "Cactus4", ItemId = "(F)FreeCactus", Price = price, AvoidRepeat = false, TradeItemAmount = tradeItemAmount, TradeItemId = tradeItemId }
        };

        ShopData data = new() { Currency = 0, Owners = null, Items = shopItems };
        return data;
    }

    public static void RefreshCactus()
    {
        saveShopCactus.Clear();
        for (int saleIndex = 0; saleIndex < 4; saleIndex++)
        {
            Item newCactus = ItemRegistry.Create("(F)FreeCactus");
            saveShopCactus.Add(newCactus);
        }
        AddItemsToCactusShop();
    }

    public void DrawOverSign()
    {
        if (Game1.getLocationFromName("DesertFestival") is not DesertFestival festival) return;
        Map map = festival.Map;
        map.AddTileSheet(new TileSheet(id: "Z_CactusSignUpdate", map, Helper.ModContent.GetInternalAssetName("assets/CactusSignTileSheet.png").Name, new xTile.Dimensions.Size(8, 8), new xTile.Dimensions.Size(64)));

        layer = map.GetLayer("Front2");

        for (int xT = 0; xT < layer.LayerWidth; xT++)
        {
            for (int yT = 0; yT < layer.LayerHeight; yT++)
            {
                Tile? checkTile = layer.Tiles[xT, yT];
                if (checkTile == null) continue;
                if (checkTile.TileSheet.Id == "desert-festival-text" && checkTile.TileIndex == 3)
                {
                    layer.Tiles[xT, yT] = new StaticTile(layer, map.GetTileSheet("Z_CactusSignUpdate"), BlendMode.Alpha, 3);
                    layer.Tiles[xT + 1, yT] = new StaticTile(layer, map.GetTileSheet("Z_CactusSignUpdate"), BlendMode.Alpha, 4);
                    x = xT;
                    y = yT;
                    ResetMap = true;
                    return;
                }
            }
        }

        return;
    }
}

