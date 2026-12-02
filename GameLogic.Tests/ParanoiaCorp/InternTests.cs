using GameLogic.ParanoiaCorp.Attributes;
using GameLogic.ParanoiaCorp.Roles;

namespace GameLogic.Tests.ParanoiaCorp
{
    [TestClass]
    public class InternTests
    {
        [TestMethod]
        public void Intern_HasNoOvertimeAbility()
        {
            ParanoiaRoleTestHelpers.AssertNoOvertimeAbility(new Intern(), Team.CORPORATION);
        }
    }
}