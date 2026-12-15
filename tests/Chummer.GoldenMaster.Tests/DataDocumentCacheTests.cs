using System;
using System.IO;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class DataDocumentCacheTests
	{
		private static readonly string CustomBooksPath =
			Path.Combine(AppHost.AppDirectory, "data", "custom_cachetest_books.xml");
		private static readonly string CustomImprovementsPath =
			Path.Combine(AppHost.AppDirectory, "data", "custom_cachetest_improvements.xml");

		// - a killed run skips the finally blocks below and leaves the files behind
		public DataDocumentCacheTests()
		{
			File.Delete(CustomBooksPath);
			File.Delete(CustomImprovementsPath);
		}

		[Fact]
		public void LoadHandsOutTheCachedDocument()
		{
			Assert.Same(XmlManager.Instance.Load("books.xml"), XmlManager.Instance.Load("books.xml"));
		}

		[Fact]
		public void ACustomFileStaysInTheDocumentUntilItIsRemoved()
		{
			Assert.Null(Book("Cache Test"));
			WriteCustomBook("Cache Test");
			try
			{
				Assert.NotNull(Book("Cache Test"));
			}
			finally
			{
				File.Delete(CustomBooksPath);
			}
			Assert.Null(Book("Cache Test"));
		}

		[Fact]
		public void ARewrittenCustomFileReplacesItsOldContent()
		{
			WriteCustomBook("Cache Test Old");
			try
			{
				Assert.NotNull(Book("Cache Test Old"));
				DateTime written = File.GetLastWriteTimeUtc(CustomBooksPath);
				WriteCustomBook("Cache Test New");
				// Two writes can fall into one clock tick.
				File.SetLastWriteTimeUtc(CustomBooksPath, written.AddMinutes(1));

				Assert.Null(Book("Cache Test Old"));
				Assert.NotNull(Book("Cache Test New"));
			}
			finally
			{
				File.Delete(CustomBooksPath);
			}
		}

		[Fact]
		public void ACustomEntryNamedLikeADataEntryIsDropped()
		{
			WriteCustomBook("Arsenal");
			try
			{
				XmlNodeList arsenal = XmlManager.Instance.Load("books.xml").SelectNodes("/chummer/books/book[name = \"Arsenal\"]");

				Assert.Equal(1, arsenal.Count);
				Assert.Equal("AR", arsenal[0]["code"].InnerText);
			}
			finally
			{
				File.Delete(CustomBooksPath);
			}
		}

		[Fact]
		public void TheImprovementsFileTakesNoCustomFile()
		{
			File.WriteAllText(CustomImprovementsPath, "<chummer><improvements><improvement>"
				+ "<name>Cache Test</name><id>cachetest</id></improvement></improvements></chummer>");
			try
			{
				Assert.Null(XmlManager.Instance.Load("improvements.xml")
					.SelectSingleNode("/chummer/improvements/improvement[name = \"Cache Test\"]"));
			}
			finally
			{
				File.Delete(CustomImprovementsPath);
			}
		}

		[Fact]
		public void AWriteToACachedDocumentIsReported()
		{
			XmlDocument books = XmlManager.Instance.Load("books.xml");
			try
			{
				books.DocumentElement.AppendChild(books.CreateElement("cachetest"));

				Assert.Equal(new[] { "books.xml" }, DataDocumentCache.Changed(new[] { "books.xml", "gear.xml" }));
				Assert.Null(XmlManager.Instance.Load("books.xml").SelectSingleNode("/chummer/cachetest"));
			}
			finally
			{
				DataDocumentCache.Forget("books.xml");
			}
		}

		[Fact]
		public void ACustomFileRemovedAfterItsLoadIsNotReported()
		{
			WriteCustomBook("Cache Test");
			try
			{
				Assert.NotNull(Book("Cache Test"));
			}
			finally
			{
				File.Delete(CustomBooksPath);
			}

			Assert.Empty(DataDocumentCache.Changed(new[] { "books.xml" }));
		}

		[Fact]
		public void EveryCachedFileIsListed()
		{
			XmlManager.Instance.Load("books.xml");
			XmlManager.Instance.Load("gear.xml");

			Assert.Contains("books.xml", DataDocumentCache.FileNames());
			Assert.Contains("gear.xml", DataDocumentCache.FileNames());
		}

		[Fact]
		public void AFailedLoadLeavesNoEntryToCheck()
		{
			Assert.Throws<FileNotFoundException>(() => XmlManager.Instance.Load("cachetest_missing.xml"));

			Assert.DoesNotContain("", DataDocumentCache.FileNames());
		}

		private static void WriteCustomBook(string name)
		{
			File.WriteAllText(CustomBooksPath, "<chummer><books><book><name>" + name + "</name>"
				+ "<code>CACHETEST</code></book></books></chummer>");
		}

		private static XmlNode Book(string name)
		{
			return XmlManager.Instance.Load("books.xml").SelectSingleNode("/chummer/books/book[name = \"" + name + "\"]");
		}
	}
}
