using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.ValueProps;

namespace __MOD_NAMESPACE__.__MOD_CODE_NAMESPACE__;

[Pool(typeof(IroncladCardPool))]
public class __CARD_CLASS__() : CustomCardModel(
    __CARD_COST__,
    CardType.__CARD_TYPE__,
    CardRarity.__CARD_RARITY__,
    TargetType.__TARGET_TYPE__)
{
    public override List<(string, string)>? Localization =>
        new CardLoc("__CARD_TITLE__", "__CARD_DESCRIPTION__");

    protected override HashSet<CardTag> CanonicalTags => new HashSet<CardTag>
    {
        CardTag.__PRIMARY_TAG__
    };

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(__BASE_DAMAGE__m, ValueProp.Move)
    ];

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay play)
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
        DynamicVars.Damage.UpgradeValueBy(__UPGRADE_DAMAGE__m);
    }
}
