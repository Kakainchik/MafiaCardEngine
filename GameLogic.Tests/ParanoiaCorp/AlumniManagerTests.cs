using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Extensions;
using GameLogic.ParanoiaCorp.Roles;

namespace GameLogic.Tests.ParanoiaCorp
{
    [TestClass]
    public class AlumniManagerTests
    {
        [TestMethod]
        public void AlumniManager_HasFiredEmployeeChatAndNoOvertimeAbility()
        {
            var role = new AlumniManager();

            ParanoiaRoleTestHelpers.AssertNoOvertimeAbility(role, Team.OUTSOURCE);
            Assert.IsTrue(role.IsUniqie());
            CollectionAssert.AreEquivalent(
                new[] { ChatScope.OUTSOURCE, ChatScope.FIRED },
                role.GetChatScopeAttributes().Select(attribute => attribute.Scope).ToArray());
        }
    }
}