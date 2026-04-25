using BaseLib.Abstracts;
using BaseLib.Utils;
using BaseLib.Utils.Attributes;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.ValueProps;


namespace Potent_Strike.Potent_StrikeCode;
[Pool(typeof(IroncladCardPool))]
//[CustomID("POTENT_STRIKE")]
public class PotentStrike() : CustomCardModel(2,
    CardType.Attack, CardRarity.Common,
    TargetType.AnyEnemy)
{
    public override List<(string, string)>? Localization =>
        new CardLoc("Potent Strike", "Deal {Damage:diff()} damage.");

    protected override HashSet<CardTag> CanonicalTags => new HashSet<CardTag> {CardTag.Strike};
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(15m, ValueProp.Move)];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        await DamageCmd
            .Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(5m);
    }
}
