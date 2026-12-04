using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.GameData.Shops;
using StardewValley.Menus;
using StardewValley.BellsAndWhistles;
using StardewValley.Objects.Trinkets;
using StardewValley.TerrainFeatures;
using StardewValley.Objects;

namespace DesertFestivalCactusShop;

internal class CactusShopMenu : ShopMenu
{
    public static string RandomizeText = "Randomize";
    public static ClickableTextureComponent RandomBG;

    public CactusShopMenu(ShopData data) : base(shopId: "CactusShop", shopData: data, ownerData: null)
    {
        int width = SpriteText.getWidthOfString(RandomizeText);
        RandomBG = new(
            new(base.xPositionOnScreen, base.yPositionOnScreen - 100, 44 + 40 + width + 10 + 8, 90),
            null,
            Rectangle.Empty,
            4f);
        if (Game1.content.DoesAssetExist<Texture2D>("Portraits/CactusMan_Default"))
        {
            base.portraitTexture = Game1.content.Load<Texture2D>("Portraits/CactusMan_Default");
            string dialogueText = "So you want another cactus, eh? Can't blame ya!";
            base.potraitPersonDialogue = Game1.parseText(dialogueText ?? Game1.content.LoadString("Strings\\StringsFromCSFiles:ShopMenu.cs.11457"), Game1.dialogueFont, 304);
        }
    }

    public override void draw(SpriteBatch b)
    {
        base.draw(b);
        RandomBG.draw(b);
        IClickableMenu.drawTextureBox(b, Game1.mouseCursors, new Rectangle(384, 373, 18, 18), RandomBG.bounds.X, RandomBG.bounds.Y, RandomBG.bounds.Width, RandomBG.bounds.Height, Color.White, 4f);
        IClickableMenu.drawTextureBox(b, Game1.mouseCursors, new Rectangle(380, 360, 12, 12), RandomBG.bounds.X + 20 + 2, RandomBG.bounds.Y + 20 + 4, 48, 48, Color.White, 4f , drawShadow: false);
        SpriteText.drawString(b, RandomizeText, RandomBG.bounds.X + 33 + 44, RandomBG.bounds.Y + 20 + 6 );
        drawMouse(b);
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (RandomBG.containsPoint(x, y))
        {
            ModEntry.RefreshCactus();
        }
        else base.receiveLeftClick(x, y, playSound);
    }

    public override void performHoverAction(int x, int y)
    {
        base.performHoverAction(x, y);
        string addTooltip = ModEntry.Instance.Config.TooltipOption;
        if (addTooltip != "None")
        {
            for (int i = 0; i < this.forSaleButtons.Count; i++)
            {
                if (this.currentItemIndex + i < this.forSale.Count && this.forSaleButtons[i].containsPoint(x, y))
                {
                    ISalable item = this.forSale[this.currentItemIndex + i];
                    if (item is not RandomizedPlantFurniture plant) return;
                    if (this.canPurchaseCheck == null || this.canPurchaseCheck(this.currentItemIndex + i))
                    {
                        this.hoverText = item.getDescription();
                        int top = plant.topIndex.Value;
                        int mid = plant.middleIndex.Value;
                        int bot = plant.bottomIndex.Value;

                        if (addTooltip == "Numbered" || addTooltip == "Both")
                        {
                            int number = (top * 24 * 16) + (mid * 16) + (bot + 1);
                            //assuming for now that no mods add additional cacti
                            this.hoverText += $"\r\n\r\n{number}/9216";
                        }
                        if (addTooltip == "Components" || addTooltip == "Both")
                        {
                            this.hoverText += $"\r\n\r\nTop: {top}";
                            this.hoverText += $"\r\nMiddle: {mid}";
                            this.hoverText += $"\r\nBottom: {bot}";
                        }
                        
                        this.boldTitleText = item.DisplayName;
                        if (!this._isStorageShop)
                        {
                            this.hoverPrice = ((this.itemPriceAndStock != null && this.itemPriceAndStock.TryGetValue(item, out var stock)) ? stock.Price : item.salePrice());
                        }
                        this.hoveredItem = item;
                        this.forSaleButtons[i].scale = Math.Min(this.forSaleButtons[i].scale + 0.03f, 1.1f);
                    }
                }
                else
                {
                    this.forSaleButtons[i].scale = Math.Max(1f, this.forSaleButtons[i].scale - 0.03f);
                }
            }
        }
    }
}
