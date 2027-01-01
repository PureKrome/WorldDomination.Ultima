namespace WorldDomination.Ultima.Two.DomainTests.Talk.TalkPeopleTests;

public sealed class RoleTests
{
    [Fact]
    public void Role_GivenAnotherTile_ShouldBeNull()
    {
        TalkPeople.Role(0x10).ShouldBeNull();
        TalkPeople.TalkFilePerson(12).ShouldBe("PERSON 12");
    }
}
