using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SpacetimeDB.Types;
using Vela.Data;
using Vela.Entities;
using Vela.Events;
using Vela.Mappers;
using Xunit;
using SdkItemStack = SpacetimeDB.Types.ItemStack;
using SdkItemListPossibility = SpacetimeDB.Types.ItemListPossibility;
using SdkToolRequirement = SpacetimeDB.Types.ToolRequirement;

namespace Vela.Tests;

// Mapping of descriptor tables into the Postgres records the recipe graph is built from.
// Item and cargo ids overlap (e.g. 1 is both Hex Coin and Sagi Bird), so every stack must carry its type.
public class DescriptorMapperTests
{
    private static readonly JsonSerializerOptions JsonOptions =
        new ServiceCollection().AddJsonSerializer().BuildServiceProvider().GetRequiredService<JsonSerializerOptions>();

    [Fact]
    public void CraftingRecipe_KeepsItemTypeOnStacks()
    {
        var row = new CraftingRecipeDesc
        {
            Id = 10,
            Name = "Harvest {0}",
            TimeRequirement = 1.5f,
            StaminaRequirement = 2.5f,
            RequiredClaimTechId = 7,
            RequiredKnowledges = [100],
            BlockingKnowledges = [200],
            ToolRequirements = [new SdkToolRequirement { ToolType = 3, Level = 2, Power = 4 }],
            ConsumedItemStacks = [new InputItemStack { ItemId = 1, Quantity = 1, ItemType = ItemType.Cargo, ConsumptionChance = 1 }],
            CraftedItemStacks = [new SdkItemStack { ItemId = 1, Quantity = 5, ItemType = ItemType.Item }],
        };

        var mapped = new CraftingRecipeDescMapper().Map(row);

        Assert.Equal(BitcraftItemType.Cargo, Assert.Single(mapped.ConsumedItemStacks).ItemType);
        Assert.Equal(BitcraftItemType.Item, Assert.Single(mapped.ProducedItemStacks).ItemType);
        Assert.Equal(4, Assert.Single(mapped.ToolRequirements).Power);
        Assert.Equal(1.5f, mapped.TimeRequirement);
        Assert.Equal(2.5f, mapped.StaminaRequirement);
        Assert.Equal(7, mapped.RequiredClaimTechId);
        Assert.Equal([100], mapped.RequiredKnowledges);
        Assert.Equal([200], mapped.BlockingKnowledges);

        // jsonb columns are written with the app's serializer options.
        Assert.Contains("\"ItemType\":\"cargo\"", JsonSerializer.Serialize(mapped.ConsumedItemStacks, JsonOptions));
        Assert.Contains("\"ItemType\":\"item\"", JsonSerializer.Serialize(mapped.ProducedItemStacks, JsonOptions));
    }

    [Fact]
    public void ItemList_KeepsItemTypeOnEntries()
    {
        var row = new ItemListDesc
        {
            Id = 20,
            Name = "Pack",
            Possibilities =
            [
                new SdkItemListPossibility
                {
                    Probability = 1,
                    Items =
                    [
                        new SdkItemStack { ItemId = 1010001, Quantity = 1, ItemType = ItemType.Cargo },
                        new SdkItemStack { ItemId = 1010001, Quantity = 2, ItemType = ItemType.Item },
                    ],
                },
            ],
        };

        var items = Assert.Single(new ItemListDescMapper().Map(row).Possibilities).Items;

        Assert.Equal([BitcraftItemType.Cargo, BitcraftItemType.Item], items.Select(x => x.ItemType));
    }

    [Fact]
    public void ExtractionRecipe_KeepsItemTypeAndDropsEmptyYields()
    {
        var row = new ExtractionRecipeDesc
        {
            Id = 40,
            ResourceId = 50,
            VerbPhrase = "Chop",
            RequiredKnowledges = [100],
            ConsumedItemStacks = [new InputItemStack { ItemId = 1, Quantity = 1, ItemType = ItemType.Item, ConsumptionChance = 1 }],
            ExtractedItemStacks =
            [
                new ProbabilisticItemStack { ItemStack = new SdkItemStack { ItemId = 1, Quantity = 2, ItemType = ItemType.Cargo }, Probability = 0.25f },
                new ProbabilisticItemStack { ItemStack = null, Probability = 0.5f },
            ],
        };

        var mapped = new ExtractionRecipeDescMapper().Map(row);

        Assert.Equal(BitcraftItemType.Item, Assert.Single(mapped.ConsumedItemStacks).ItemType);
        var extracted = Assert.Single(mapped.ExtractedItemStacks);
        Assert.Equal("1", extracted.ItemId);
        Assert.Equal(BitcraftItemType.Cargo, extracted.ItemType);
        Assert.Equal(0.25f, extracted.Probability);
        Assert.Equal(50, mapped.ResourceId);
        Assert.Equal([100], mapped.RequiredKnowledges);
    }

    [Fact]
    public void EnemyDesc_KeepsDropsAndKeysByEnemyType()
    {
        // Sagi Bird as the game ships it (a kill gives the Sagi Bird cargo, id 1, also Hex Coin's item id),
        // plus an item drop with a chance (as monsters have) and an empty entry, which is skipped.
        var row = new EnemyDesc
        {
            EnemyType = 2,
            Name = "Sagi Bird",
            CombatActionsIds = [7],
            MaxHealth = 100,
            Radius = 0.5f,
            DefenseLevel = 1,
            IconAddress = "GeneratedIcons/Other/Animals/GrassBird",
            ExtractedItemStacks =
            [
                new ProbabilisticItemStack { ItemStack = new SdkItemStack { ItemId = 1, Quantity = 1, ItemType = ItemType.Cargo, Durability = null }, Probability = 1f },
                new ProbabilisticItemStack { ItemStack = new SdkItemStack { ItemId = 1050001, Quantity = 2, ItemType = ItemType.Item, Durability = 0 }, Probability = 0.1f },
                new ProbabilisticItemStack { ItemStack = null, Probability = 0.5f },
            ],
            ExperiencePerDamageDealt = [new ExperienceStackF32 { SkillId = 9, Quantity = 2.7f }],
            Tier = 1,
            Tag = "Huntable Animal",
            Rarity = Rarity.Common,
            Huntable = true,
        };

        var mapped = new EnemyDescMapper().Map(row);

        Assert.Equal("2", mapped.Id);
        Assert.True(mapped.Huntable);
        Assert.Equal(BitcraftItemRarity.Common, mapped.Rarity);
        Assert.Equal([7], mapped.CombatActionsIds);
        Assert.Equal(2, mapped.ExtractedItemStacks.Length);
        Assert.Equal(new BitcraftEnemyDrop("1", 1, BitcraftItemType.Cargo, null, 1f), mapped.ExtractedItemStacks[0]);
        Assert.Equal(new BitcraftEnemyDrop("1050001", 2, BitcraftItemType.Item, 0, 0.1f), mapped.ExtractedItemStacks[1]);
        Assert.Equal(new BitcraftExperienceStack(9, 2.7f), Assert.Single(mapped.ExperiencePerDamageDealt));

        // Drops read like extraction recipe yields, with the stack's durability added.
        Assert.Equal(
            "[{\"ItemId\":\"1\",\"Quantity\":1,\"ItemType\":\"cargo\",\"Durability\":null,\"Probability\":1}]",
            JsonSerializer.Serialize(mapped.ExtractedItemStacks[..1], JsonOptions));
    }

    [Fact]
    public void PlaceableDesc_KeepsEveryField()
    {
        // Infused Fertile Tree Seed as the game ships it.
        var mapped = new PlaceableDescMapper().Map(new PlaceableDesc
        {
            Id = 27770332, Name = "Infused Fertile Tree Seed", Tag = "Tree Seed", Tier = 3, Description = "A tree seed.",
            Rarity = Rarity.Common, ModelAssetName = "Placeables/FertileSeeds", IconAssetName = "GeneratedIcons/Other/FertileTreeSeedPlaceable",
            MaxHealth = 1, VisibleToOthers = false, SpawnsOnLand = true, LandElevationMin = 0, LandElevationMax = 1000,
            SpawnsInWater = false, WaterDepthMin = 0, WaterDepthMax = 1000, EnemyParamsId = [],
        });

        Assert.Equal("27770332", mapped.Id);
        Assert.Equal(BitcraftItemRarity.Common, mapped.Rarity);
        Assert.Equal(1000, mapped.LandElevationMax);
        Assert.Empty(mapped.EnemyParamsId!);
    }

    [Fact]
    public void PlaceablePlacementDesc_KeepsInputItemRequirementsAndBiomes()
    {
        var mapped = new PlaceablePlacementDescMapper().Map(new PlaceablePlacementDesc
        {
            Id = 71359054, PlacedPlaceableId = 802317031,
            InputItem = new SdkItemStack { ItemId = 459345988, Quantity = 1, ItemType = ItemType.Item, Durability = 0 },
            RequiredTime = 2f,
            LevelRequirements = [new SpacetimeDB.Types.LevelRequirement { SkillId = 7, Level = 43 }],
            ToolRequirements = [new SdkToolRequirement { ToolType = 13, Level = 4, Power = 1 }],
            RequiredKnowledges = [], BlockingKnowledges = [],
            RequiredBiomes = [Biome.Canyon, Biome.Jungle, Biome.TropicalCanopy],
            RequiredPavingTier = -1, MinDistanceToPlayerClaims = 20, MinDistanceToGroup = 20,
            MinDistanceToOtherPlaceables = 1, MinDistanceToExistingFootprints = 1,
            Buildings = [], RecipePerformanceId = 403, SelfBuffs = [], AcceptablePavements = [],
        });

        Assert.Equal("71359054", mapped.Id);
        Assert.Equal(new BitcraftPlaceableItemStack("459345988", 1, BitcraftItemType.Item, 0), mapped.InputItem);
        Assert.Equal([BitcraftBiome.Canyon, BitcraftBiome.Jungle, BitcraftBiome.TropicalCanopy], mapped.RequiredBiomes);
        Assert.Equal(-1, mapped.RequiredPavingTier);
        Assert.Equal(new Vela.Events.ToolRequirement(13, 4, 1), Assert.Single(mapped.ToolRequirements));
        Assert.Equal(
            "{\"ItemId\":\"459345988\",\"Quantity\":1,\"ItemType\":\"item\",\"Durability\":0}",
            JsonSerializer.Serialize(mapped.InputItem, JsonOptions));
        Assert.Equal("[\"canyon\",\"jungle\",\"tropicalCanopy\"]", JsonSerializer.Serialize(mapped.RequiredBiomes, JsonOptions));
    }

    [Fact]
    public void PlaceableGrowthDesc_KeepsTimeAndBothOutcomeLists()
    {
        var mapped = new PlaceableGrowthDescMapper().Map(new PlaceableGrowthDesc
        {
            Id = 18468596, PlaceableId = 1616375963, Time = [30f, 45f],
            Outcomes = [new PlaceableGrowthOutcome { Probability = 0.25f, PlaceableId = 5 }],
            ShowTimeLeft = true,
            OutcomesV2 = [new PlaceableGrowthOutcomeV2 { Probability = 1f, PlaceableId = 6, RadiusMin = 1, RadiusMax = 3 }],
        });

        Assert.Equal("18468596", mapped.Id);
        Assert.Equal([30f, 45f], mapped.Time);
        Assert.Equal(new BitcraftPlaceableGrowthOutcome(0.25f, 5), Assert.Single(mapped.Outcomes));
        Assert.Equal(new BitcraftPlaceableGrowthOutcomeV2(1f, 6, 1, 3), Assert.Single(mapped.OutcomesV2!));
    }

    [Fact]
    public void PlaceableInteractionDesc_KeepsStacksOutcomesAndBuffs()
    {
        // Watering a planted seed: consumes a water item, may leave a different placeable behind.
        var mapped = new PlaceableInteractionDescMapper().Map(new PlaceableInteractionDesc
        {
            Id = 22606414, VerbPhrase = "Water", PlaceableId = 453391029,
            RequiredKnowledges = [], BlockingKnowledges = [],
            ConsumedItemStacks = [new InputItemStack { ItemId = 11007, Quantity = 1, ItemType = ItemType.Item, DiscoveryScore = 0, ConsumptionChance = 0.5f }],
            OutputItemStacks = [],
            ToolRequirements = [new SdkToolRequirement { ToolType = 9, Level = 5, Power = 1 }],
            LevelRequirements = [new SpacetimeDB.Types.LevelRequirement { SkillId = 11, Level = 53 }],
            ExperiencePerProgress = [new ExperienceStackF32 { SkillId = 11, Quantity = 140f }],
            TimeRequirement = 2f, StaminaRequirement = 0.75f, Range = 1, PowerMultiplier = 1f, RecipePerformanceId = 882,
            OnDestroyOutcomes = [new PlaceableGrowthOutcomeV2 { Probability = 1f, PlaceableId = 222370421 }],
            SelfBuffs = [new PlaceableSelfBuffChance { BuffId = 3, Chance = 0.1f, Duration = null }],
            OnDestroyYield = [new SdkItemStack { ItemId = 11006, Quantity = 1, ItemType = ItemType.Cargo, Durability = 0 }],
        });

        Assert.Equal("22606414", mapped.Id);
        Assert.Equal(new BitcraftPlaceableInputStack("11007", 1, BitcraftItemType.Item, 0, 0.5f), Assert.Single(mapped.ConsumedItemStacks));
        Assert.Equal(new BitcraftExperienceStack(11, 140f), Assert.Single(mapped.ExperiencePerProgress));
        Assert.Equal(222370421, Assert.Single(mapped.OnDestroyOutcomes!).PlaceableId);
        Assert.Equal(new BitcraftPlaceableSelfBuff(3, 0.1f, null), Assert.Single(mapped.SelfBuffs!));
        Assert.Equal(new BitcraftPlaceableItemStack("11006", 1, BitcraftItemType.Cargo, 0), Assert.Single(mapped.OnDestroyYield!));
        Assert.Contains("\"ConsumptionChance\":0.5", JsonSerializer.Serialize(mapped.ConsumedItemStacks, JsonOptions));
    }

    [Fact]
    public void ConstructionRecipeDesc_KeepsItemsAndCargoApartWithClaimTech()
    {
        // Cooking Station as the game ships it: items and cargo in separate lists, gated on a claim tech.
        var mapped = new ConstructionRecipeDescMapper().Map(new ConstructionRecipeDesc
        {
            Id = 1009, Name = "Cooking Station", TimeRequirement = 2f, StaminaRequirement = 0.75f, ConsumedBuilding = 0,
            RequiredInteriorTier = -1,
            LevelRequirements = [new SpacetimeDB.Types.LevelRequirement { SkillId = 15, Level = 1 }],
            ToolRequirements = [new SdkToolRequirement { ToolType = 14, Level = 1, Power = 1 }],
            ConsumedItemStacks = [new InputItemStack { ItemId = 1050001, Quantity = 5, ItemType = ItemType.Item, DiscoveryScore = 1, ConsumptionChance = 1 }],
            ConsumedCargoStacks =
            [
                new InputItemStack { ItemId = 1000, Quantity = 1, ItemType = ItemType.Cargo, DiscoveryScore = 1, ConsumptionChance = 1 },
                new InputItemStack { ItemId = 2000, Quantity = 1, ItemType = ItemType.Cargo, DiscoveryScore = 1, ConsumptionChance = 1 },
            ],
            ConsumedShards = 0,
            ExperiencePerProgress = [new ExperienceStackF32 { SkillId = 15, Quantity = 1.4f }],
            DiscoveryTriggers = [1365060029], RequiredKnowledges = [], RequiredClaimTechIds = [254714033],
            FullDiscoveryScore = 1, ToolMeshIndex = 0, BuildingDescriptionId = 1013, RequiredPavingTier = -1,
            ActionsRequired = 50, InstantlyBuilt = false, RecipePerformanceId = 538,
        });

        Assert.Equal("1009", mapped.Id);
        Assert.Equal(1013, mapped.BuildingDescriptionId);
        Assert.Equal(50, mapped.ActionsRequired);
        Assert.Equal([254714033], mapped.RequiredClaimTechIds);
        Assert.Equal(new Vela.Events.ToolRequirement(14, 1, 1), Assert.Single(mapped.ToolRequirements));
        Assert.Equal(new BitcraftExperienceStack(15, 1.4f), Assert.Single(mapped.ExperiencePerProgress));
        Assert.Equal(
            "[{\"ItemId\":\"1050001\",\"Quantity\":5,\"ItemType\":\"item\"}]",
            JsonSerializer.Serialize(mapped.ConsumedItemStacks, JsonOptions));
        Assert.Equal(
            "[{\"ItemId\":\"1000\",\"Quantity\":1,\"ItemType\":\"cargo\"},{\"ItemId\":\"2000\",\"Quantity\":1,\"ItemType\":\"cargo\"}]",
            JsonSerializer.Serialize(mapped.ConsumedCargoStacks, JsonOptions));
    }

    [Fact]
    public void ClaimTechDesc_KeepsInputsRequirementsAndUnlocks()
    {
        // Tier 7 Township as the game ships it.
        var mapped = new ClaimTechDescMapper().Map(new ClaimTechDesc
        {
            Id = 315153795, Name = "Tier 7 Township", Description = "Upgrade your township.", Tier = 7,
            TechType = ClaimTechType.Settlement, SuppliesCost = 13500, ResearchTime = 0,
            Requirements = [700, 1425977115],
            Input =
            [
                new SdkItemStack { ItemId = 828972621, Quantity = 6750, ItemType = ItemType.Item, Durability = 0 },
                new SdkItemStack { ItemId = 1160169553, Quantity = 105, ItemType = ItemType.Item, Durability = 0 },
            ],
            Members = 0, Area = 11000, Supplies = 354000, XpToMintHexCoin = 0,
            UnlocksTechs = [800, 1510210914], CannotBeResearched = false, BlockingClaimTechs = [], NotShownInUi = false,
            DestroyMultiplier = 15f,
        });

        Assert.Equal("315153795", mapped.Id);
        Assert.Equal("Settlement", mapped.TechType);
        Assert.Equal([700, 1425977115], mapped.Requirements);
        Assert.Equal([800, 1510210914], mapped.UnlocksTechs);
        Assert.False(mapped.CannotBeResearched);
        Assert.False(mapped.NotShownInUi);
        Assert.Equal(
            "[{\"ItemId\":\"828972621\",\"Quantity\":6750,\"ItemType\":\"item\"},{\"ItemId\":\"1160169553\",\"Quantity\":105,\"ItemType\":\"item\"}]",
            JsonSerializer.Serialize(mapped.Input, JsonOptions));
    }

    [Fact]
    public void ItemAndCargoDesc_KeepWhetherTheMarketRefusesThem()
    {
        var item = new ItemDesc { Id = 1, Name = "Deed", Description = "", Tag = "Deed", IconAssetName = "", CannotListOnMarketplace = true };
        var cargo = new CargoDesc { Id = 1, Name = "Shipment", Description = "", Tag = "Shipment", IconAssetName = "", CannotListOnMarketplace = true };

        Assert.True(new ItemDescMapper().Map(item).CannotListOnMarketplace);
        Assert.True(new CargoItemDescMapper().Map(cargo).CannotListOnMarketplace);
    }

    [Fact]
    public void ResourceDesc_KeepsItemTypeOnYield()
    {
        var row = new ResourceDesc
        {
            Id = 50,
            Name = "Rough Tree",
            Description = "",
            Tag = "Tree",
            Rarity = Rarity.Common,
            OnDestroyYield = [new SdkItemStack { ItemId = 1010001, Quantity = 1, ItemType = ItemType.Cargo }],
            IconAssetName = "GeneratedIcons/Other/Resources/RoughTree",
            IgnoreDamage = true,
        };

        var mapped = new ResourceDescMapper().Map(row);

        Assert.Equal(BitcraftItemType.Cargo, Assert.Single(mapped.OnDestroyYield).ItemType);
        Assert.Equal(BitcraftItemRarity.Common, mapped.Rarity);
        Assert.Equal("Tree", mapped.Tag);
        Assert.Equal("GeneratedIcons/Other/Resources/RoughTree", mapped.IconAssetName);
        Assert.True(mapped.IgnoreDamage);
    }

    [Fact]
    public void BuildingDesc_KeepsFunctionsAndIcon()
    {
        var row = new BuildingDesc
        {
            Id = 30,
            Name = "Workbench",
            Description = "",
            Functions = [new BuildingFunction { FunctionType = 5, Level = 2, AllowedItemIdPerSlot = [] }],
            IconAssetName = "GeneratedIcons/Other/Buildings/Workbench",
        };

        var mapped = new BuildingDescMapper().Map(row);
        var function = Assert.Single(mapped.Functions);

        Assert.Equal(5, function.FunctionType);
        Assert.Equal(2, function.Level);
        Assert.Equal("GeneratedIcons/Other/Buildings/Workbench", mapped.IconAssetName);
    }

    [Fact]
    public void ActionLog_CargoDeposit_ConvertsToIsCargo()
    {
        var row = new ActionLogState
        {
            Id = 1,
            ObjectEntityId = 2,
            SubjectEntityId = 3,
            SubjectName = "player",
            Data = new ActionLogData.DepositItem(new SdkItemStack { ItemId = 3000, Quantity = 1, ItemType = ItemType.Cargo }),
        };

        var converged = ConvergeDbConverters.ToConverge(new ActionLogStateMapper().Map(row), "bitcraft-live-3");

        Assert.Equal(3000UL, converged.ActionItemId);
        Assert.True(converged.ActionIsCargo);
    }

    [Fact]
    public void FoodAndTerraformRecipe_AreKeyedAndKeepWhatTheyGive()
    {
        var food = new FoodDescMapper().Map(new FoodDesc
        {
            ItemId = 1711291420,
            Stamina = 2,
            Buffs = [new BuffEffect { BuffId = 477324431 }],
            OutputItemStacks = [new SdkItemStack { ItemId = 1, Quantity = 3, ItemType = ItemType.Cargo }],
        });
        Assert.Equal("1711291420", food.Id);
        Assert.Null(Assert.Single(food.Buffs).Duration);
        Assert.Equal(new Vela.Events.ItemStack("1", 3, BitcraftItemType.Cargo), Assert.Single(food.OutputItemStacks));

        var dig = new TerraformRecipeDescMapper().Map(new TerraformRecipeDesc
        {
            Difference = 4,
            ActionsCount = 16,
            OutputItemStacks =
            [
                new() { ItemStack = new SdkItemStack { ItemId = 1711291420, Quantity = 1, ItemType = ItemType.Item }, Probability = 0.25f },
                new() { ItemStack = null, Probability = 1 },
            ],
        });
        Assert.Equal("4", dig.Id);
        Assert.Null(dig.ToolRequirement);
        Assert.Equal(new BitcraftProbabilisticItemStack("1711291420", 1, BitcraftItemType.Item, 0.25f), Assert.Single(dig.OutputItemStacks));

        // Rows from before the game gave them outputs have none.
        Assert.Empty(new FoodDescMapper().Map(new FoodDesc { ItemId = 2 }).OutputItemStacks);
        Assert.Empty(new TerraformRecipeDescMapper().Map(new TerraformRecipeDesc()).OutputItemStacks);
    }

    [Fact]
    public void PostgresTypes_AreAllInDbModel()
    {
        // DescriptorDbWriter.BuildDefinition throws at populate time for any [Postgres] type missing
        // from the model; building the model needs no live connection.
        var options = new DbContextOptionsBuilder<VelaDbContext>()
            .UseNpgsql("Host=localhost")
            .UseSnakeCaseNamingConvention()
            .Options;
        using var db = new VelaDbContext(options, JsonOptions);

        foreach (var type in new[] { typeof(BitcraftSkillDesc), typeof(BitcraftToolTypeDesc), typeof(BitcraftBuildingTypeDesc), typeof(BitcraftToolDesc),
            typeof(BitcraftExtractionRecipe), typeof(BitcraftSecondaryKnowledgeDesc), typeof(BitcraftResourceDesc),
            typeof(BitcraftDeployableDesc), typeof(BitcraftItemConversionRecipe), typeof(BitcraftTravelerTradeOrder), typeof(BitcraftEnemyDesc),
            typeof(BitcraftPlaceableDesc), typeof(BitcraftPlaceablePlacementDesc), typeof(BitcraftPlaceableGrowthDesc), typeof(BitcraftPlaceableInteractionDesc),
            typeof(BitcraftConstructionRecipeDesc), typeof(BitcraftClaimTechDesc), typeof(BitcraftFoodDesc), typeof(BitcraftTerraformRecipeDesc) })
        {
            Assert.Contains(type, BitcraftEventBase.PostgresTypes);
            Assert.NotNull(db.Model.FindEntityType(type));
        }
    }
}
