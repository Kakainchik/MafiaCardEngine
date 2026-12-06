using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Extensions;
using GameLogic.ParanoiaCorp.Roles;

namespace GameLogic.Tests.ParanoiaCorp
{
    [TestClass]
    public class ShareholderTests
    {
        [TestMethod]
        public void Shareholder_HasCorporationTeamAndWritableShareholderChat()
        {
            var role = new Shareholder();

            ParanoiaRoleTestHelpers.AssertNoOvertimeAbility(role, Team.CORPORATION);
            Assert.AreEqual(ChatScope.SHAREHOLDER, role.GetChatScopeAttributes().Single().Scope);
            Assert.IsTrue(role.GetChatScopeAttributes().Single().CanWrite);
        }
    }
}
