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
		private static readonly string OverrideBooksPath =
			Path.Combine(AppHost.AppDirectory, "data", "override_cachetest_books.xml");

		// - a killed run skips the finally blocks below and leaves the files behind
		public DataDocumentCacheTests()
		{
			File.Delete(CustomBooksPath);
			File.Delete(CustomImprovementsPath);
			File.Delete(OverrideBooksPath);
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
				// Same length: only the write time tells the two apart.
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
		public void ABrokenFileIsReportedAndTheCheckGoesOn()
		{
			XmlManager.Instance.Load("books.xml");
			XmlDocument gear = XmlManager.Instance.Load("gear.xml");
			File.WriteAllText(CustomBooksPath, "<chummer><books>");
			try
			{
				gear.DocumentElement.AppendChild(gear.CreateElement("cachetest"));

				string[] reported = DataDocumentCache.Changed(new[] { "books.xml", "gear.xml" });

				Assert.Equal(2, reported.Length);
				Assert.StartsWith("books.xml (rebuild threw XmlException", reported[0]);
				Assert.Equal("gear.xml", reported[1]);
			}
			finally
			{
				File.Delete(CustomBooksPath);
				DataDocumentCache.Forget("gear.xml");
			}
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
		public void AFailedLoadAddsNoEntry()
		{
			Assert.Throws<FileNotFoundException>(() => XmlManager.Instance.Load("cachetest_missing.xml"));

			Assert.DoesNotContain("", DataDocumentCache.FileNames());
		}

		// A merge that throws comes after the base file: the entry must not exist before it.
		[Fact]
		public void ABrokenCustomFileAddsNoEntry()
		{
			DataDocumentCache.Forget("books.xml");
			File.WriteAllText(CustomBooksPath, "<chummer><books>");
			try
			{
				Assert.Throws<XmlException>(() => XmlManager.Instance.Load("books.xml"));

				Assert.DoesNotContain("", DataDocumentCache.FileNames());
			}
			finally
			{
				File.Delete(CustomBooksPath);
			}
			Assert.NotNull(Book("Arsenal"));
		}

		[Fact]
		public void AnOverrideFileStaysInTheDocumentUntilItIsRemoved()
		{
			Assert.Equal("AR", Book("Arsenal")["code"].InnerText);
			File.WriteAllText(OverrideBooksPath, "<chummer><books><book><name>Arsenal</name>"
				+ "<code>CACHETEST</code></book><book><name>Cache Test</name><code>CACHETEST</code></book></books></chummer>");
			try
			{
				Assert.Equal("CACHETEST", Book("Arsenal")["code"].InnerText);
				// An override only replaces: read as a custom file it would add this one.
				Assert.Null(Book("Cache Test"));
			}
			finally
			{
				File.Delete(OverrideBooksPath);
			}
			Assert.Equal("AR", Book("Arsenal")["code"].InnerText);
		}

		[Fact]
		public void ARewriteWithinOneTickIsSeenByItsLength()
		{
			WriteCustomBook("Cache Test");
			try
			{
				Assert.NotNull(Book("Cache Test"));
				DateTime written = File.GetLastWriteTimeUtc(CustomBooksPath);
				WriteCustomBook("Cache Test Longer");
				File.SetLastWriteTimeUtc(CustomBooksPath, written);

				Assert.Null(Book("Cache Test"));
				Assert.NotNull(Book("Cache Test Longer"));
			}
			finally
			{
				File.Delete(CustomBooksPath);
			}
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
