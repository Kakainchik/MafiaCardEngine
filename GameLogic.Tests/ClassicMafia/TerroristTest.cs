using GameLogic.ClassicMafia.Cycles.Night;
using GameLogic.ClassicMafia.Roles;

namespace GameLogic.Tests.ClassicMafia
{
    [TestClass]
    public class TerroristTest
    {
        [TestMethod]
        public void TerroristBlow_TargetAndHimself_BothIsKilled()
        {
            //Arrange
            Player terrorist = new Player(1L, new Terrorist());
            Player doctor = new Player(2L, new Doctor());

            List<Player> p = new List<Player>
            {
                terrorist, doctor
            };
            NightCycle night = new NightCycle(p);

            //Act
            night.ConfirmAction(terrorist, doctor);
            night.ExecuteActions();

            //Assert
            Assert.IsFalse(terrorist.IsAlive);
            Assert.IsFalse(doctor.IsAlive);
        }

        [TestMethod]
        public void TerroristBlow_DoctorHeals_TargetIsKilled()
        {
            //Arrange
            Player terrorist = new Player(1L, new Terrorist());
            Player doctor = new Player(2L, new Doctor());
            Player citizen = new Player(3L, new Citizen());

            List<Player> p = new List<Player>
            {
                terrorist, doctor, citizen
            };
            NightCycle night = new NightCycle(p);

            //Act
            night.ConfirmAction(terrorist, citizen);
            night.ConfirmAction(doctor, citizen);

            night.ExecuteActions();

            //Assert
            Assert.IsFalse(terrorist.IsAlive);
            Assert.IsFalse(doctor.IsAlive);
            Assert.IsFalse(citizen.IsAlive);
        }

        [TestMethod]
        public void EveryoneVisitsBlowTarget_ExceptDoctor_EveryoneIsKilled()
        {
            //Arrange
            Player terrorist = new Player(1L, new Terrorist());
            Player police = new Player(2L, new Policeman());
            Player mafia = new Player(3L, new Mafia());
            Player whore = new Player(4L, new Whore());
            Player doctor = new Player(5L, new Doctor());

            List<Player> p = new List<Player>
            {
                terrorist, police, mafia, whore, doctor
            };
            NightCycle night = new NightCycle(p);

            //Act
            night.ConfirmAction(terrorist, doctor);
            night.ConfirmAction(police, doctor);
            night.ConfirmAction(mafia, doctor);
            night.ConfirmAction(whore, doctor);

            night.ExecuteActions();

            //Assert
            foreach(var player in p)
            {
                Assert.IsFalse(player.IsAlive);
            }
        }

        [TestMethod]
        public void TerroristBlow_WhoreBlocks_NobodyIsKilled()
        {
            //Arrange
            Player terrorist = new Player(1L, new Terrorist());
            Player doctor = new Player(2L, new Doctor());
            Player whore = new Player(3L, new Whore());

            List<Player> p = new List<Player>
            {
                terrorist, doctor, whore
            };
            NightCycle night = new NightCycle(p);

            //Act
            night.ConfirmAction(terrorist, doctor);
            night.ConfirmAction(whore, terrorist);

            night.ExecuteActions();

            //Assert
            Assert.IsTrue(terrorist.IsAlive);
            Assert.IsTrue(doctor.IsAlive);
        }

        [TestMethod]
        public void TerroristBlow_TargetLeftHome_OnlyTerroristIsKilled()
        {
            //Arrange
            Player terrorist = new Player(1L, new Terrorist());
            Player doctor = new Player(2L, new Doctor());
            Player citizen = new Player(3L, new Citizen());

            List<Player> p = new List<Player>
            {
                terrorist, doctor, citizen
            };
            NightCycle night = new NightCycle(p);

            //Act
            night.ConfirmAction(terrorist, doctor);
            night.ConfirmAction(doctor, citizen);

            night.ExecuteActions();

            //Assert
            Assert.IsFalse(terrorist.IsAlive);
            Assert.IsTrue(doctor.IsAlive);
            Assert.IsTrue(citizen.IsAlive);
        }
    }
}