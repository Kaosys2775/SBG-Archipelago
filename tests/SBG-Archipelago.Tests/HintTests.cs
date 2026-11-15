using System.Collections.Generic;
using System.Linq;

using SbgArchipelago.Core;

using Xunit;

namespace SbgArchipelago.Tests
{
    public class HintTests
    {
        private static readonly string[] Holes =
        {
            "Hole Access: Coast 1 - Twin Beach",
            "Hole Access: Coast 3 - Cove",
            "Hole Access: Coast 10 - Treasure Island",
            "Hole Access: Coast 11 - Atoll",
            "Hole Access: Forest 3 - Roundabout",
            "Hole Access: Snow 12 - Ice Skating",
        };

        private static readonly string[] Courses = { "Coast", "Forest", "Snow" };

        private static HintContext Context(bool wholeCourses = false) => new HintContext(Holes, Courses, wholeCourses);

        private static string Resolve(string query, bool wholeCourses = false)
        {
            HintResolution resolution = HintResolver.Resolve(query, Context(wholeCourses));
            return resolution.ItemName;
        }

        [Theory]
        [InlineData("power", "Progressive Power Cap")]
        [InlineData("Power Cap", "Progressive Power Cap")]
        [InlineData("progressive power cap", "Progressive Power Cap")]
        [InlineData("free aim", "Free Aim")]
        [InlineData("FreeAim", "Free Aim")]
        [InlineData("dive", "Dive")]
        [InlineData("JUMP", "Jump")]
        public void Resolve_AbilityWords_GiveTheItemName(string query, string expected)
        {
            Assert.Equal(expected, Resolve(query));
        }

        [Theory]
        [InlineData("angle 45", "Angle 45")]
        [InlineData("45", "Angle 45")]
        [InlineData("45°", "Angle 45")]
        [InlineData("30 degrees", "Angle 30")]
        [InlineData("Angle 5", "Angle 5")]
        public void Resolve_AngleForms_GiveTheAngleItem(string query, string expected)
        {
            Assert.Equal(expected, Resolve(query));
        }

        [Theory]
        [InlineData("47")]
        [InlineData("75")]
        public void Resolve_NumbersThatAreNotAnAngle_AreNotAnItem(string query)
        {
            Assert.Null(Resolve(query));
        }

        [Theory]
        [InlineData("box airhorn", "Item Box: Airhorn")]
        [InlineData("airhorn", "Item Box: Airhorn")]
        [InlineData("rocket launcher", "Item Box: RocketLauncher")]
        [InlineData("item box Railgun", "Item Box: Railgun")]
        [InlineData("magnet", "Item Box: Electromagnet")]
        [InlineData("burger", "Item Box: JumboBurger")]
        [InlineData("camera", "Item Box: FlashCamera")]
        public void Resolve_BoxItems_GiveTheBoxItemName(string query, string expected)
        {
            Assert.Equal(expected, Resolve(query));
        }

        [Fact]
        public void Resolve_PartOfSeveralBoxItems_ListsTheChoices()
        {
            HintResolution resolution = HintResolver.Resolve("rocket", Context());

            Assert.True(resolution.IsAmbiguous);
            Assert.Contains("Item Box: RocketLauncher", resolution.Choices);
            Assert.Contains("Item Box: RocketDriver", resolution.Choices);
        }

        [Theory]
        [InlineData("cove", "Hole Access: Coast 3 - Cove")]
        [InlineData("hole cove", "Hole Access: Coast 3 - Cove")]
        [InlineData("coast 3", "Hole Access: Coast 3 - Cove")]
        [InlineData("Treasure Island", "Hole Access: Coast 10 - Treasure Island")]
        [InlineData("hole ice skating", "Hole Access: Snow 12 - Ice Skating")]
        public void Resolve_HoleNamesAndNumbers_GiveTheHoleItem(string query, string expected)
        {
            Assert.Equal(expected, Resolve(query));
        }

        [Fact]
        public void Resolve_CoastOne_MeansHoleOneNotHoleTen()
        {
            Assert.Equal("Hole Access: Coast 1 - Twin Beach", Resolve("coast 1"));
        }

        [Fact]
        public void Resolve_TheFullItemName_IsKeptWhateverTheLetterCase()
        {
            Assert.Equal("Hole Access: Forest 3 - Roundabout", Resolve("hole access: forest 3 - roundabout"));
        }

        [Fact]
        public void Resolve_CourseNameWhenWholeCoursesAreUnlocked_GivesTheCourseItem()
        {
            Assert.Equal("Forest Access", Resolve("forest", wholeCourses: true));
        }

        [Fact]
        public void Resolve_CourseNameWhenHolesAreUnlockedOneByOne_ListsItsHoles()
        {
            HintResolution resolution = HintResolver.Resolve("coast", Context(wholeCourses: false));

            Assert.True(resolution.IsAmbiguous);
            Assert.All(resolution.Choices, choice => Assert.StartsWith("Hole Access: Coast", choice));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("banana")]
        [InlineData("zzzz")]
        public void Resolve_SomethingUnknown_FindsNothing(string query)
        {
            HintResolution resolution = HintResolver.Resolve(query, Context());

            Assert.False(resolution.IsResolved);
            Assert.False(resolution.IsAmbiguous);
        }

        [Theory]
        [InlineData("!hint power", true, "hint", "power")]
        [InlineData("  !HINT   angle 45 ", true, "hint", "angle 45")]
        [InlineData("!hint", true, "hint", "")]
        [InlineData("!hint_location Complete Coast 3 - Cove", true, "hint_location", "Complete Coast 3 - Cove")]
        [InlineData("!status", true, "status", "")]
        [InlineData("hello there", false, "", "")]
        [InlineData("! not a command", false, "", "")]
        [InlineData("!", false, "", "")]
        [InlineData("", false, "", "")]
        public void TryParse_Messages_AreCommandsOnlyWhenTheyStartWithABang(string message, bool isCommand, string command, string arguments)
        {
            Assert.Equal(isCommand, ChatCommand.TryParse(message, out string parsedCommand, out string parsedArguments));
            Assert.Equal(command, parsedCommand);
            Assert.Equal(arguments, parsedArguments);
        }

        [Fact]
        public void IsHint_OnlyTheHintCommand_TakesFriendlyNames()
        {
            Assert.True(ChatCommand.IsHint("hint"));
            Assert.False(ChatCommand.IsHint("hint_location"));
            Assert.False(ChatCommand.IsHint("status"));
        }
    }
}
