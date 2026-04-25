using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils.Attributes;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;

namespace BloodDefense.BloodDefenseCode;

[Pool(typeof(IroncladCardPool))]
[CustomID("BLOOD_DEFENSE")]
public class BloodDefense() : CustomCardModel(2,
    CardType.Skill, CardRarity.Uncommon,
    TargetType.Self)
{
    private sealed class TriggerCountVar(string name) : IntVar(name, 0m)
    {
        public override void UpdateCardPreview(CardModel card, CardPreviewMode previewMode, Creature? target, bool runGlobalHooks)
        {
            if (card is BloodDefense bloodDefense)
                PreviewValue = bloodDefense.ComputeTriggerCount();
            else
                PreviewValue = 0m;
        }
    }
    public override bool GainsBlock => true;

    public override List<(string, string)>? Localization =>
        new CardLoc("Blood Defense", "Gain {Block:diff()} block for each time you've lost HP on your turn. {Triggers} Times");

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(5m, ValueProp.Move),
        new TriggerCountVar("Triggers")
    ];
    
    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        await CreatureCmd.TriggerAnim(base.Owner.Creature, "Cast", base.Owner.Character.CastAnimDelay);
        SfxCmd.Play("event:/sfx/characters/ironclad/ironclad_blood_wall");
        VfxCmd.PlayOnCreature(Owner.Creature,"vfx/vfx_blood_wall");
        decimal triggerCount = ComputeTriggerCount();
        if(triggerCount <= 0) return;
        // Intentionally apply in multiple events to preserve per-gain interactions.
        for (int i = 0; i < triggerCount; i++)
        {
            await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        }
    }

    private int ComputeTriggerCount()
    {
        var creature = Owner?.Creature;
        var combatState = creature?.CombatState;

        if (creature == null || combatState == null)
            return 0;

        int lostHpOnPlayerTurns = CombatManager.Instance.History.Entries
            .OfType<DamageReceivedEntry>()
            .Where(entry => ReferenceEquals(entry.Receiver, creature))
            .Where(entry => entry.CurrentSide == creature.Side)
            .Count(entry => entry.Result.UnblockedDamage > 0);

        return lostHpOnPlayerTurns;
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2m);
    }
}
