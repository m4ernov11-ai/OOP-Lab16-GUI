using Lab5.Core.Text;
using Xunit;

namespace Lab5.Tests.Core;

public class CreationalPatternsTests
{
    [Fact]
    public void DocumentBuilder_BuildsHierarchicalTreeWithFluentApi()
    {
        // Act
        Root doc = new DocumentBuilder("Design Patterns Guide")
            .AddSection("Creational")
                .AddParagraph("p1", "Builder simplifies complex tree construction.")
                .AddLink("l1", "GoF", "https://example.com")
            .EndSection()
            .Build();

        // Assert
        Assert.Single(doc.Children);
        var section = Assert.IsType<Heading>(doc.Children[0]);
        Assert.Equal("Creational", section.Name);
        Assert.Equal(2, section.Children.Count);
    }

    [Fact]
    public void AbstractFactory_SwitchesRepresentationBetweenPlainTextAndHtml()
    {
        // Arrange
        ITextElementFactory plainFactory = new PlainTextFactory();
        ITextElementFactory htmlFactory = new HtmlTextFactory();

        // Act
        var plainDoc = new DocumentBuilder("Report", plainFactory)
            .AddSection("Summary")
                .AddParagraph("p1", "Hello World")
            .EndSection()
            .Build();

        var htmlDoc = new DocumentBuilder("Report", htmlFactory)
            .AddSection("Summary")
                .AddParagraph("p1", "Hello World")
            .EndSection()
            .Build();

        // Assert
        Assert.Contains("Document: Report", plainDoc.Render());
        Assert.Contains("<article data-title=\"Report\">", htmlDoc.Render());
        Assert.Contains("<h1>Summary</h1>", htmlDoc.Render());
        Assert.Contains("<p>Hello World</p>", htmlDoc.Render());
    }

    [Fact]
    public void Prototype_DeepClonesSubtreeWithNewIds()
    {
        // Arrange
        var original = new DocumentBuilder("Doc")
            .AddSection("TemplateSection")
                .AddParagraph("item", "Reusable block")
            .EndSection()
            .Build();

        var section = original.Children[0];

        // Act
        var cloned = section.CloneElement("ClonedSection");

        // Assert
        Assert.NotEqual(section.Id, cloned.Id);
        Assert.Equal("ClonedSection", cloned.Name);
        var clonedContainer = Assert.IsType<Heading>(cloned);
        Assert.Single(clonedContainer.Children);
        Assert.NotEqual(((Container)section).Children[0].Id, clonedContainer.Children[0].Id);
    }
}
