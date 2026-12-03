using System;

namespace Leaving.Minigames.MoonBattle
{
    /// <summary>What happened in one round.</summary>
    public struct TurnOutcome
    {
        /// <summary>The phase this round was played under.</summary>
        public MoonPhase phase;
        public int myRoll;
        public int myTotal;
        public int myDamage;
        public bool cancelled;
        public string theirMove;
        public int theirRoll;
        public int theirDamage;
    }

    /// <summary>The rules of the pretend moon battle. No scene, no randomness of its own beyond the die it is given.</summary>
    public class BattleRules
    {
        readonly MoonBattleConfig config;
        readonly Func<int> die;
        int bendsLeft;

        public int Round { get; private set; } = 1;
        /// <summary>The phase of the round about to be played. After PlayRound it is the next round's phase; the outcome carries the one played.</summary>
        public MoonPhase Phase => (MoonPhase)((Round - 1) % 4);
        public int MyHearts { get; private set; }
        public int TheirHearts { get; private set; }
        public bool Over => MyHearts <= 0 || TheirHearts <= 0;
        public bool Won => TheirHearts <= 0;
        public bool PlayerBentRules { get; private set; }

        /// <param name="die">Returns a roll from 1 to the config's dieSides.</param>
        public BattleRules(MoonBattleConfig config, Func<int> die)
        {
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            this.die = die ?? throw new ArgumentNullException(nameof(die));
            MyHearts = config.hearts;
            TheirHearts = config.hearts;
            bendsLeft = config.opponentBends;
        }

        public BattleRules(MoonBattleConfig config, Random random)
            : this(config, DieFrom(config, random)) { }

        static Func<int> DieFrom(MoonBattleConfig config, Random random)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            if (random == null) throw new ArgumentNullException(nameof(random));
            return () => random.Next(1, config.dieSides + 1);
        }

        /// <summary>
        /// Plays one round: the player's move, then the opponent's if the battle isn't over, then the next round.
        /// Throws for a move id the player doesn't have, even after the battle is over, since a bad id is an authoring error. Otherwise does nothing once the battle is over.
        /// </summary>
        public TurnOutcome PlayRound(string playerMoveId)
        {
            BattleMove move = config.playerMoves.Find(m => m.id == playerMoveId);
            if (move == null)
                throw new ArgumentException($"Unknown move '{playerMoveId}'.", nameof(playerMoveId));

            var outcome = new TurnOutcome { phase = Phase };
            if (Over)
                return outcome;

            if (move.bendsRules)
            {
                // Bending the rules skips the roll and always lands. The opponent can't cancel it.
                PlayerBentRules = true;
                outcome.myDamage = 1;
            }
            else
            {
                outcome.myRoll = die();
                outcome.myTotal = Total(outcome.myRoll, move);
                outcome.myDamage = Damage(outcome.myTotal);
                if (outcome.myDamage > 0 && bendsLeft > 0)
                {
                    bendsLeft--;
                    outcome.myDamage = 0;
                    outcome.cancelled = true;
                }
            }
            TheirHearts = Math.Max(0, TheirHearts - outcome.myDamage);

            if (!Over)
            {
                BattleMove theirs = ChooseOpponentMove();
                if (theirs != null)
                {
                    outcome.theirMove = theirs.id;
                    outcome.theirRoll = die();
                    outcome.theirDamage = Damage(Total(outcome.theirRoll, theirs));
                    MyHearts = Math.Max(0, MyHearts - outcome.theirDamage);
                }
            }

            Round++;
            return outcome;
        }

        int Total(int roll, BattleMove move) => roll + (move.suits == Phase ? config.phaseBonus : 0);

        int Damage(int total) => total >= config.critOn ? 2 : total >= config.hitOn ? 1 : 0;

        BattleMove ChooseOpponentMove()
        {
            if (config.opponentMoves.Count == 0)
                return null;
            // Crescent has no suited opponent move, so it falls back to the first.
            return config.opponentMoves.Find(m => m.suits == Phase) ?? config.opponentMoves[0];
        }
    }
}
