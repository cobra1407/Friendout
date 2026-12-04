using FluentAssertions;
using Friendout.Domain.DTOs.EquipmentList;
using Friendout.Mcp.Tools;

namespace Friendout.Test;

public class EquipmentListUpdateMapperTests
{
    [Test]
    public void ToUpdateDto_WhenNothingChanges_KeepsNameIconAndItems()
    {
        var dto = EquipmentListUpdateMapper.ToUpdateDto(BuildList(), new EquipmentListChanges());

        dto.Name.Should().Be("Hiking");
        dto.Icon.Should().Be("mountain");
        dto.Items.Should().Equal("Boots", "Water", "Map");
    }

    [Test]
    public void ToUpdateDto_WhenOnlyTheNameChanges_KeepsTheIconInsteadOfFallingBackToTheDefault()
    {
        var dto = EquipmentListUpdateMapper.ToUpdateDto(BuildList(), new EquipmentListChanges { Name = " Trek " });

        dto.Name.Should().Be("Trek");
        dto.Icon.Should().Be("mountain");
    }

    [Test]
    public void ToUpdateDto_WhenIconChanges_UsesTheNewIcon()
    {
        var dto = EquipmentListUpdateMapper.ToUpdateDto(BuildList(), new EquipmentListChanges { Icon = "tent" });

        dto.Icon.Should().Be("tent");
        dto.Name.Should().Be("Hiking");
    }

    [Test]
    public void ToUpdateDto_WhenItemsAreAdded_AppendsThemAfterTheExistingOnes()
    {
        var dto = EquipmentListUpdateMapper.ToUpdateDto(
            BuildList(), new EquipmentListChanges { AddItems = ["Sandwich", " Hat "] });

        dto.Items.Should().Equal("Boots", "Water", "Map", "Sandwich", "Hat");
    }

    [Test]
    public void ToUpdateDto_WhenAnAddedItemAlreadyExists_IgnoresItWhateverItsCase()
    {
        var dto = EquipmentListUpdateMapper.ToUpdateDto(
            BuildList(), new EquipmentListChanges { AddItems = ["water", "Sandwich", "SANDWICH"] });

        dto.Items.Should().Equal("Boots", "Water", "Map", "Sandwich");
    }

    [Test]
    public void ToUpdateDto_WhenItemsAreRemoved_DropsThemWhateverTheirCase()
    {
        var dto = EquipmentListUpdateMapper.ToUpdateDto(
            BuildList(), new EquipmentListChanges { RemoveItems = ["water", "Unknown item"] });

        dto.Items.Should().Equal("Boots", "Map");
    }

    [Test]
    public void ToUpdateDto_WhenAnItemIsRemovedAndAddedAgain_EndsUpInTheList()
    {
        var dto = EquipmentListUpdateMapper.ToUpdateDto(
            BuildList(), new EquipmentListChanges { RemoveItems = ["Water"], AddItems = ["Water"] });

        dto.Items.Should().Equal("Boots", "Map", "Water");
    }

    [Test]
    public void ToUpdateDto_WhenNameAndIconAreBlank_KeepsTheCurrentOnes()
    {
        var dto = EquipmentListUpdateMapper.ToUpdateDto(
            BuildList(), new EquipmentListChanges { Name = "  ", Icon = "" });

        dto.Name.Should().Be("Hiking");
        dto.Icon.Should().Be("mountain");
    }

    [Test]
    public void ToUpdateDto_DoesNotModifyTheCurrentList()
    {
        var current = BuildList();

        EquipmentListUpdateMapper.ToUpdateDto(
            current, new EquipmentListChanges { RemoveItems = ["Boots"], AddItems = ["Hat"] });

        current.Items.Should().Equal("Boots", "Water", "Map");
    }

    private static EquipmentListDto BuildList() => new()
    {
        Id = "list-1",
        Name = "Hiking",
        Icon = "mountain",
        Items = ["Boots", "Water", "Map"]
    };
}
