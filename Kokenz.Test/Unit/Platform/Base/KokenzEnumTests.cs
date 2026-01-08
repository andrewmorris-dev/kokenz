using Kokenz.Web.Platform.Base;

namespace Kokenz.Test.Unit.Platform.Base;

public static class KokenzEnumTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class KokenzEnumShould
    {
        [Fact]
        public void ResolveByNameAndValue()
        {
            SampleEnum.List.Count.ShouldBeGreaterThanOrEqualTo(2);

            KokenzEnum<SampleEnum>.FromName("First").ShouldBe(SampleEnum.First);
            KokenzEnum<SampleEnum>.FromValue(2).ShouldBe(SampleEnum.Second);
        }

        [Fact]
        public void ThrowForUnknownName()
        {
            Should.Throw<ArgumentException>(() => KokenzEnum<SampleEnum>.FromName("missing"));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class LookupEntityShould
    {
        [Fact]
        public void InitializeFromEnumValue()
        {
            var lookup = new SampleLookup(SampleEnum.Second);

            lookup.Id.ShouldBe(2);
            lookup.Name.ShouldBe("Second");
            lookup.ShortName.ShouldBeNull();
            lookup.Description.ShouldBeNull();
            lookup.SortOrder.ShouldBe(2);
        }

        [Fact]
        public void ExposeAllEnumInstances()
        {
            LookupEntity<SampleEnum>.GetAllEnumInstances().ShouldBe(SampleEnum.List);
        }
    }

    private sealed class SampleEnum : KokenzEnum<SampleEnum>
    {
        public static readonly SampleEnum First = new("First", 1);
        public static readonly SampleEnum Second = new("Second", 2);

        private SampleEnum(string name, int value) : base(name, value)
        {
        }
    }

    private sealed class SampleLookup : LookupEntity<SampleEnum>
    {
        public SampleLookup()
        {
        }

        public SampleLookup(SampleEnum value) : base(value)
        {
        }
    }
}
