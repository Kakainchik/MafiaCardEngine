using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Extensions;
using GameLogic.ParanoiaCorp.Roles;

namespace GameLogic.Tests.ParanoiaCorp
{
    [TestClass]
    public class EvangelistTests
    {
        [TestMethod]
        public void Evangelist_CanWriteInStartupChatAndHasNoOvertimeAbility()
        {
            var role = new Evangelist();

            ParanoiaRoleTestHelpers.AssertNoOvertimeAbility(role, Team.STARTUP);
            Assert.IsTrue(role.GetChatScopeAttributes().Single().CanWrite);
            Assert.AreEqual(ChatScope.STARTUP, role.GetChatScopeAttributes().Single().Scope);
        }
    }
}