using Godot;
using System;
using static CardData;

public enum CardName
{
    Yeti,
    Bunny,
    Egg,
    Potplant,
    Frog,
    Armadillo,
    Bat,
    Cloud,
    Ghost,
    Golem,
    Mushroom,
    Slime,
    Snake,
    DrawTwo,
    Fire,
    Blitz,
    Potion,
    Nuclear,
    Knife,
    Tent,
    DrawThree
}

public partial class AllCards : Node
{
    public static object[] _allCardObjects =[
        CardName.Yeti, 
        PlayCost(3),
        "Deals 6 damage to target creature.",
        (int target) => { GetTarget(target).DealDamage(6); },
        EffectCost(1),
        Health(25),
        
        CardName.Bunny, 
        PlayCost(1),
        "Deals 4 damage to all opponent's creatures.",
        () => { DealDamageOpponentCreatures(4); },
        EffectCost(2),
        Health(16),

        CardName.Snake, 
        PlayCost(3), 
        "Deals 10 damage to target creature.",
        (int target) => { GetTarget(target).DealDamage(10); },
        EffectCost(2),
        Health(20),

        CardName.Golem, 
        PlayCost(3), 
        "Deals 6 damage to all opponent's creatures.",
        () => { DealDamageOpponentCreatures(6); },
        EffectCost(3),
        Health(26),

        CardName.Ghost, 
        PlayCost(2), 
        "Deals 6 damage to target creature.",
        (int target) => { GetTarget(target).DealDamage(6); },
        EffectCost(1),
        Health(20),

        CardName.Bat, PlayCost(2), "Deals 4 damage to target creature and heals own creatures by 2.",
        (int target) => {
            GetTarget(target).DealDamage(4);
            HealTurnPlayerCreatures(2);
        },
        EffectCost(2),
        Health(14),

        CardName.Potplant, PlayCost(2), "Heals 8 damage to target creature.",
        (int target) => { GetTarget(target).Heal(8); },
        EffectCost(1),
        Health(15),

        CardName.Egg, PlayCost(2), "Deals 3 damage to all opponent's creatures and heals own creatures by 3.",
        () => {
            DealDamageOpponentCreatures(3);
            HealTurnPlayerCreatures(3);
        },
        EffectCost(1),
        Health(18),

        CardName.Mushroom, PlayCost(2), "Heals 6 damage to your creatures.",
        () => { HealTurnPlayerCreatures(6); },
        EffectCost(2),
        Health(18),

        CardName.Frog, PlayCost(1), "Deals 4 damage to target creature.",
        (int target) => { GetTarget(target).DealDamage(4); },
        EffectCost(1),
        Health(12),

        CardName.Slime, PlayCost(1), "Deals 2 damage to all opponent's creatures and Draw 1 card.",
        () => {
            DealDamageOpponentCreatures(2);
            Draw(1);
        },
        EffectCost(1),
        Health(12),

        CardName.Armadillo, PlayCost(1), "Deals 2 damage to all opponent's creatures.", // FIXED: Damage added
        () => { DealDamageOpponentCreatures(2); },
        EffectCost(1),
        Health(30),

        CardName.Cloud, PlayCost(1), "Draw 1 card.",
        () => { Draw(1); },
        EffectCost(1),
        Health(10),
        //
        // //Spells
        CardName.Fire, PlayCost(2), "Deals 6 damage to all opponent's creatures.",
        () => { DealDamageOpponentCreatures(6); },

        CardName.Blitz, PlayCost(1), "Deals 5 damage to all opponent's creatures.",
        () => { DealDamageOpponentCreatures(5); },

        CardName.Potion, PlayCost(1), "Damage all opponent's creatures by 3 then heal all friendly creatures by 4.",
        () => {
            DealDamageOpponentCreatures(3);
            HealTurnPlayerCreatures(4);
        },

        CardName.DrawTwo, PlayCost(1), "Draw 2 cards.",
        () => { Draw(2); },

        CardName.Nuclear, PlayCost(2), "Deals 12 damage to ALL creatures.",
        () => {
            DealDamageOpponentCreatures(12);
            DealDamageTurnPlayerCreatures(12);
        },

        CardName.Knife, PlayCost(1), "Deals 2 damage to all opponent's creatures and Draw 1 card.",
        () => {
            DealDamageOpponentCreatures(2);
            Draw(1);
        },

        CardName.Tent, PlayCost(2), "Heals 6 damage to all friendly creatures and Draw 1 card.",
        () => {
            HealTurnPlayerCreatures(6);
            Draw(1);
        },

        CardName.DrawThree, PlayCost(2), "Draw 3 cards.",
        () => { Draw(3); },
    ];
}