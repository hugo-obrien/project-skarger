using NUnit.Framework;
using _Project.Scripts.Units.Commands;

namespace ProjectSkarger.Tests.EditMode
{
    public class CommandAdmissionPolicyTests
    {
        [TestCase(true, false, false, CommandAdmission.Replace)]
        [TestCase(true, false, true, CommandAdmission.Replace)]
        [TestCase(false, true, false, CommandAdmission.Replace)]
        [TestCase(false, true, true, CommandAdmission.Append)]
        [TestCase(false, false, false, CommandAdmission.Replace)]
        [TestCase(false, false, true, CommandAdmission.Replace)]
        public void PlayerCommand_UsesExpectedAdmission(
            bool queueIsEmpty,
            bool queueHasPlayerCommands,
            bool appendRequested,
            CommandAdmission expected)
        {
            CommandAdmission actual = CommandAdmissionPolicy.Evaluate(
                queueIsEmpty, queueHasPlayerCommands, CommandSource.Player, appendRequested);

            Assert.AreEqual(expected, actual);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AiCommand_AppendsOnlyWhenQueueIsEmpty(bool queueIsEmpty)
        {
            CommandAdmission expected = queueIsEmpty ? CommandAdmission.Append : CommandAdmission.Reject;

            CommandAdmission actual = CommandAdmissionPolicy.Evaluate(
                queueIsEmpty, queueHasPlayerCommands: !queueIsEmpty, CommandSource.AI, appendRequested: false);

            Assert.AreEqual(expected, actual);
        }

        [TestCase(false, true)]
        [TestCase(false, false)]
        public void AiCommand_IsRejectedWhenQueueIsNotEmpty(bool queueHasPlayerCommands, bool appendRequested)
        {
            CommandAdmission actual = CommandAdmissionPolicy.Evaluate(
                queueIsEmpty: false,
                queueHasPlayerCommands: queueHasPlayerCommands,
                source: CommandSource.AI,
                appendRequested: appendRequested);

            Assert.AreEqual(CommandAdmission.Reject, actual);
        }
    }
}
