using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Damageable;

[TestFixture]
[TestOf(typeof(PassiveDamageComponent))]
public sealed class PassiveDamageTest : GameTest
{
    private static readonly (ProtoId<DamageTypePrototype> TypeId, int Amount) Damage= ("Blunt", 5);

    private const string TestPassiveHealer = "TestPassiveHealer";

    [TestPrototypes]
    private const string Prototypes = $"""
        - type: entity
          name: {TestPassiveHealer}
          id: TestPassiveHealer
          components:
            - type: MobState
            - type: Damageable
            - type: Injurable
            - type: PassiveDamage
              intervalHaltOnDamageTaken: 5s
              allowedStates:
              - Alive
              damage:
                types:
                  Blunt: -1
        """;

    [SidedDependency(Side.Server)] private readonly DamageableSystem _sDamageable = default!;

    [Test]
    [Description("Ensures that damage can be healed passively.")]
    public async Task PassiveHealing()
    {
        await CreateTestMap();

        var body = await SpawnAtPosition(TestPassiveHealer, TestMap.GridCoords);
        var damage = new DamageSpecifier(SProtoMan.Index(Damage.TypeId), Damage.Amount);
        _sDamageable.ChangeDamage(body, damage, ignoreResistances: true);
        var initialDamage = _sDamageable.GetTotalDamage(body);

        await Server.WaitAssertion(() =>
        {
            Assume.That(initialDamage > 0, "Entity was not damaged!");
        });

        Server.RunTicks(100);

        await Server.WaitAssertion(() =>
        {
            var laterDamage = _sDamageable.GetTotalDamage(body);
            Assert.That(laterDamage < initialDamage, "Entity did not heal passively!");
        });
    }

}
