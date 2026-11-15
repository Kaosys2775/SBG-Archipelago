using SbgArchipelago.Core;

using Xunit;

namespace SbgArchipelago.Tests
{
    public class ItemNamesTests
    {
        // The enum is internal to the mod, so the expected kind is written as its name.
        [Theory]
        [InlineData("Angle 60", "Angle")]
        [InlineData("Angle 5", "Angle")]
        [InlineData("Free Aim", "FreeAim")]
        [InlineData("Progressive Power Cap", "PowerCap")]
        [InlineData("Coast Access", "Course")]
        [InlineData("City Access", "Course")]
        [InlineData("Hole Access: Coast 1 - Twin Beach", "HoleAccess")]
        // A hole's own name can look like another item's suffix; the hole prefix must win.
        [InlineData("Hole Access: Snow 5 - Booby Trap", "HoleAccess")]
        [InlineData("Hole Access: City 2 - Back Access", "HoleAccess")]
        [InlineData("Item Box: Coffee", "BoxItem")]
        [InlineData("Item Box Pickup", "Filler")]
        [InlineData("Ice Block Trap", "Trap")]
        [InlineData("Flashbang Trap", "Trap")]
        [InlineData("Angle sixty", "Unknown")]
        [InlineData("Banana", "Unknown")]
        [InlineData("", "Unknown")]
        [InlineData(null, "Unknown")]
        public void Classify_ItemName_ReturnsExpectedKind(string name, string expectedKind)
        {
            Assert.Equal(expectedKind, ItemNames.Classify(name).ToString());
        }

        [Fact]
        public void CourseFromAccessItem_AccessItem_ReturnsCourseName()
        {
            Assert.Equal("Coast", ItemNames.CourseFromAccessItem("Coast Access"));
        }

        [Fact]
        public void BoxItemType_BoxItem_ReturnsGameItemType()
        {
            Assert.Equal("FreezeBomb", ItemNames.BoxItemType("Item Box: FreezeBomb"));
        }
    }
}
