using System.Collections.Generic;
using UnityEngine;

namespace Leaving.Minigames.MoonBattle
{
    [CreateAssetMenu(menuName = "Leaving/Minigames/Moon Battle Config", fileName = "MoonBattle_Ch")]
    public class MoonBattleConfig : MinigameConfig
    {
        [Min(1)] public int hearts = 3;
        [Min(2)] public int dieSides = 6;
        [Tooltip("Added to a roll when the move suits the moon's phase.")]
        public int phaseBonus = 2;
        [Tooltip("Total needed to hit.")]
        public int hitOn = 4;
        [Tooltip("Total needed for 2 damage.")]
        public int critOn = 7;
        public List<BattleMove> playerMoves = new List<BattleMove>();
        public List<BattleMove> opponentMoves = new List<BattleMove>();
        [Tooltip("How many of the player's hits the opponent cancels.")]
        public int opponentBends = 1;
        public bool loopOnLoss;
        [Tooltip("0 is random.")]
        public int seed;
        [Tooltip("Someone or Pip.")]
        public string opponent = "Someone";

        /// <summary>A new config for Chapter 3: Someone, who bends the rules once, and a loss repeats.</summary>
        public static MoonBattleConfig CreateChapter3()
        {
            var config = CreateInstance<MoonBattleConfig>();
            config.talkPrefix = "Ch3_Battle";
            config.playerMoves = CoreMoves();
            config.opponentMoves = OpponentMoves();
            config.opponentBends = 1;
            config.loopOnLoss = true;
            config.opponent = "Someone";
            return config;
        }

        /// <summary>A new config for the epilogue: Pip, who doesn't bend the rules, while the player may.</summary>
        public static MoonBattleConfig CreateEpilogue()
        {
            var config = CreateInstance<MoonBattleConfig>();
            config.talkPrefix = "Epi_Battle";
            config.playerMoves = CoreMoves();
            config.playerMoves.Add(new BattleMove("make_it_up", "Make up a rule", MoonPhase.New, true));
            config.opponentMoves = OpponentMoves();
            config.opponentBends = 0;
            config.loopOnLoss = false;
            config.opponent = "Pip";
            return config;
        }

        static List<BattleMove> CoreMoves() => new List<BattleMove>
        {
            new BattleMove("lunar_spear", "Lunar Spear", MoonPhase.Full),
            new BattleMove("pumpkin_shield", "Pumpkin Shield", MoonPhase.Half),
            new BattleMove("shadow_step", "Shadow Step", MoonPhase.New)
        };

        static List<BattleMove> OpponentMoves() => new List<BattleMove>
        {
            new BattleMove("bat_swarm", "Bat Swarm", MoonPhase.New),
            new BattleMove("harvest_glare", "Harvest Glare", MoonPhase.Full),
            new BattleMove("cloak_of_leaves", "Cloak of Leaves", MoonPhase.Half)
        };
    }
}
