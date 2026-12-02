using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Roles;

namespace GameLogic.Tests.ParanoiaCorp
{
    [TestClass]
    public class ClerkTests
    {
        [TestMethod]
        public void Clerk_HasNoOvertimeAbility()
        {
            ParanoiaRoleTestHelpers.AssertNoOvertimeAbility(new Clerk(), Team.CORPORATION);
        }
    }
}