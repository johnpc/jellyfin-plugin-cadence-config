using System.Linq;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Scores;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    /// <summary>
    /// Hardcover search responses recorded live on 2026-12-28 with a read:catalog token (trimmed to the
    /// fields the provider reads). They are the reason the matcher is as strict as it is: Typesense ranks
    /// commentary that names the author above the book itself.
    /// </summary>
    public class HardcoverRecordedTests
    {
        /// <summary>search("Project Hail Mary Andy Weir"): two summaries outrank the novel.</summary>
        private const string ProjectHailMaryWithAuthor = """
            {
              "data": {
                "search": {
                  "results": {
                    "found": 4,
                    "hits": [
                      {
                        "document": {
                          "title": "SUMMARY AND ANALYSIS OF PROJECT HAIL MARY BY ANDY WEIR",
                          "author_names": [
                            "Good Reads Publishing"
                          ],
                          "rating": 4.8,
                          "ratings_count": 5,
                          "slug": "summary-and-analysis-of-project-hail-mary-by-andy-weir",
                          "release_year": 2021,
                          "series_names": [],
                          "featured_series": {}
                        }
                      },
                      {
                        "document": {
                          "title": "Summary of Andy Weir’s Project Hail Mary",
                          "author_names": [
                            "Milkyway Media"
                          ],
                          "rating": 0.0,
                          "ratings_count": 0,
                          "slug": "summary-of-andy-weir-s-project-hail-mary",
                          "release_year": 2021,
                          "series_names": [],
                          "featured_series": {}
                        }
                      },
                      {
                        "document": {
                          "title": "Project Hail Mary",
                          "author_names": [
                            "Andy Weir"
                          ],
                          "rating": 4.51160103976124,
                          "ratings_count": 10387,
                          "slug": "project-hail-mary",
                          "release_year": 2021,
                          "series_names": [],
                          "featured_series": {}
                        }
                      },
                      {
                        "document": {
                          "title": "Project Hail Mary / Artemis/ The Martian",
                          "author_names": [
                            "Andy Weir"
                          ],
                          "rating": 0.0,
                          "ratings_count": 0,
                          "slug": "project-hail-mary-artemis-the-martian",
                          "release_year": 2022,
                          "series_names": [],
                          "featured_series": {}
                        }
                      }
                    ]
                  }
                }
              }
            }
            """;

        /// <summary>search("Beloved Toni Morrison"): five commentaries, the novel is not even on the page.</summary>
        private const string BelovedWithAuthor = """
            {
              "data": {
                "search": {
                  "results": {
                    "found": 9,
                    "hits": [
                      {
                        "document": {
                          "title": "A Crown of Stories: The Life and Language of Beloved Writer Toni Morrison: A Captivating Biography About How a Young Reader Became an Icon for Kids",
                          "author_names": [
                            "Carole Boston Weatherford",
                            "Khalif Thompson"
                          ],
                          "rating": 4.0,
                          "ratings_count": 1,
                          "slug": "a-crown-of-stories",
                          "release_year": 2024,
                          "series_names": [],
                          "featured_series": {}
                        }
                      },
                      {
                        "document": {
                          "title": "Toni Morrison: Song of Solomon / Beloved / Jazz",
                          "author_names": [
                            "Toni Morrison"
                          ],
                          "rating": 0.0,
                          "ratings_count": 0,
                          "slug": "toni-morrison-song-of-solomon-beloved-jazz",
                          "release_year": 1998,
                          "series_names": [],
                          "featured_series": {}
                        }
                      },
                      {
                        "document": {
                          "title": "Toni Morrison's Beloved",
                          "author_names": [
                            "William L. Andrews",
                            "Nellie Y. McKay"
                          ],
                          "rating": 0.0,
                          "ratings_count": 0,
                          "slug": "toni-morrisons-beloved",
                          "release_year": 1999,
                          "series_names": [],
                          "featured_series": {}
                        }
                      },
                      {
                        "document": {
                          "title": "Toni Morrison's Beloved",
                          "author_names": [
                            "Harold Bloom"
                          ],
                          "rating": 0.0,
                          "ratings_count": 0,
                          "slug": "toni-morrisons-beloved-2004",
                          "release_year": 2004,
                          "series_names": [],
                          "featured_series": {}
                        }
                      },
                      {
                        "document": {
                          "title": "Magical Realism in Toni Morrison's Beloved and Ana Castillo's So Far from God",
                          "author_names": [
                            "Jasmina Murad"
                          ],
                          "rating": 0.0,
                          "ratings_count": 0,
                          "slug": "magical-realism-in-toni-morrisons-beloved-and-ana-castillos-so-far-from-god",
                          "release_year": 2009,
                          "series_names": [],
                          "featured_series": {}
                        }
                      }
                    ]
                  }
                }
              }
            }
            """;

        /// <summary>search("Beloved"): the novel first, then four unrelated books with the same title.</summary>
        private const string BelovedTitleOnly = """
            {
              "data": {
                "search": {
                  "results": {
                    "found": 811,
                    "hits": [
                      {
                        "document": {
                          "title": "Beloved",
                          "author_names": [
                            "Toni Morrison",
                            "A.S. Byatt"
                          ],
                          "rating": 3.907046476761619,
                          "ratings_count": 667,
                          "slug": "beloved",
                          "release_year": 1987,
                          "series_names": [
                            "Beloved Trilogy"
                          ],
                          "featured_series": {
                            "position": 1.0,
                            "series": {
                              "name": "Beloved Trilogy"
                            }
                          }
                        }
                      },
                      {
                        "document": {
                          "title": "Beloved",
                          "author_names": [
                            "Corinne Michaels"
                          ],
                          "rating": 3.388888888888889,
                          "ratings_count": 9,
                          "slug": "beloved-2014",
                          "release_year": 2014,
                          "series_names": [
                            "Salvation",
                            "The Belonging Duet"
                          ],
                          "featured_series": {
                            "position": 1.0,
                            "series": {
                              "name": "The Belonging Duet"
                            }
                          }
                        }
                      },
                      {
                        "document": {
                          "title": "Beloved",
                          "author_names": [
                            "Francis Chan"
                          ],
                          "rating": 4.5,
                          "ratings_count": 2,
                          "slug": "beloved-2025",
                          "release_year": 2025,
                          "series_names": [],
                          "featured_series": {}
                        }
                      },
                      {
                        "document": {
                          "title": "Beloved",
                          "author_names": [
                            "Jane   Henry"
                          ],
                          "rating": 0.0,
                          "ratings_count": 0,
                          "slug": "beloved-05b4973f-da47-4211-8cb2-ed67a21c541a",
                          "release_year": null,
                          "series_names": [
                            "Montavio Brotherhood"
                          ],
                          "featured_series": {
                            "position": null,
                            "series": {
                              "name": "Montavio Brotherhood"
                            }
                          }
                        }
                      },
                      {
                        "document": {
                          "title": "Beloved",
                          "author_names": [
                            "Robin Lee Hatcher"
                          ],
                          "rating": 4.0,
                          "ratings_count": 1,
                          "slug": "beloved-2013",
                          "release_year": 2013,
                          "series_names": [
                            "Where the Heart Lives"
                          ],
                          "featured_series": {
                            "position": 3.0,
                            "series": {
                              "name": "Where the Heart Lives"
                            }
                          }
                        }
                      }
                    ]
                  }
                }
              }
            }
            """;

        /// <summary>search("Death's End Cixin Liu"): the book (translator listed as a co-author), a rating-less edition, the trilogy.</summary>
        private const string DeathsEnd = """
            {
              "data": {
                "search": {
                  "results": {
                    "found": 3,
                    "hits": [
                      {
                        "document": {
                          "title": "Death's End",
                          "author_names": [
                            "Cixin Liu",
                            "Ken Liu"
                          ],
                          "rating": 4.334357398873528,
                          "ratings_count": 1953,
                          "slug": "deaths-end",
                          "release_year": 2010,
                          "series_names": [
                            "Remembrance of Earth's Past"
                          ],
                          "featured_series": {
                            "position": 3.0,
                            "series": {
                              "name": "Remembrance of Earth's Past"
                            }
                          }
                        }
                      },
                      {
                        "document": {
                          "title": "Death's End",
                          "author_names": [
                            "Cixin Liu",
                            "Jeff Brown",
                            "Ken Liu"
                          ],
                          "rating": 0.0,
                          "ratings_count": 0,
                          "slug": "deaths-end-2010",
                          "release_year": 2010,
                          "series_names": [
                            "Remembrance of Earth's Past"
                          ],
                          "featured_series": {
                            "position": 3.0,
                            "series": {
                              "name": "Remembrance of Earth's Past"
                            }
                          }
                        }
                      },
                      {
                        "document": {
                          "title": "The Three-Body Problem Trilogy",
                          "author_names": [
                            "Cixin Liu",
                            "Ken Liu",
                            "Joel Martinsen"
                          ],
                          "rating": 4.133333333333333,
                          "ratings_count": 105,
                          "slug": "the-three-body-problem-trilogy",
                          "release_year": 2012,
                          "series_names": [
                            "Remembrance of Earth's Past"
                          ],
                          "featured_series": {
                            "position": 1.0,
                            "series": {
                              "name": "Remembrance of Earth's Past"
                            }
                          }
                        }
                      }
                    ]
                  }
                }
              }
            }
            """;

        /// <summary>search("A Drop of Corruption Robert Jackson Bennett"): the book, then a rating-less box set.</summary>
        private const string DropOfCorruption = """
            {
              "data": {
                "search": {
                  "results": {
                    "found": 2,
                    "hits": [
                      {
                        "document": {
                          "title": "A Drop of Corruption",
                          "author_names": [
                            "Robert Jackson Bennett"
                          ],
                          "rating": 4.426573426573427,
                          "ratings_count": 715,
                          "slug": "a-drop-of-corruption",
                          "release_year": 2025,
                          "series_names": [
                            "Ana and Din Mysteries"
                          ],
                          "featured_series": {
                            "position": 2.0,
                            "series": {
                              "name": "Ana and Din Mysteries"
                            }
                          }
                        }
                      },
                      {
                        "document": {
                          "title": "Shadow of the Leviathan Collection (2 Hardcover Books) - Tainted Cup, Drop of Corruption",
                          "author_names": [
                            "Robert Jackson Bennett"
                          ],
                          "rating": 0.0,
                          "ratings_count": 0,
                          "slug": "shadow-of-the-leviathan-collection-2-hardcover-books-tainted-cup-drop-of-corruption",
                          "release_year": 2024,
                          "series_names": [],
                          "featured_series": {}
                        }
                      }
                    ]
                  }
                }
              }
            }
            """;

        /// <summary>search("The Final Empire: Mistborn") — the Audible title shape "Title: Series, Book N": the real book, an
        /// annotations edition, the trilogy, and two split editions "(2 of 3)" / "(3 of 3)".</summary>
        private const string FinalEmpire = """
            {
              "data": {
                "search": {
                  "results": {
                    "found": 6,
                    "hits": [
                      {
                        "document": {
                          "title": "Mistborn: The Final Empire",
                          "author_names": [
                            "Brandon Sanderson"
                          ],
                          "rating": 4.45658544108575,
                          "ratings_count": 6484,
                          "slug": "mistborn",
                          "release_year": 2006,
                          "series_names": [
                            "The Mistborn Saga",
                            "The Cosmere",
                            "The Mistborn Saga: The Original Trilogy"
                          ],
                          "featured_series": {
                            "position": 1.0,
                            "series": {
                              "name": "The Mistborn Saga: The Original Trilogy"
                            }
                          }
                        }
                      },
                      {
                        "document": {
                          "title": "Mistborn: The Final Empire - Annotations",
                          "author_names": [
                            "Brandon Sanderson"
                          ],
                          "rating": 0.0,
                          "ratings_count": 0,
                          "slug": "mistborn-the-final-empire-annotations-the-final-empire-annotations",
                          "release_year": null,
                          "series_names": [
                            "The Mistborn Saga: The Original Trilogy"
                          ],
                          "featured_series": {
                            "position": null,
                            "series": {
                              "name": "The Mistborn Saga: The Original Trilogy"
                            }
                          }
                        }
                      },
                      {
                        "document": {
                          "title": "Mistborn Trilogy",
                          "author_names": [
                            "Brandon Sanderson"
                          ],
                          "rating": 4.574918566775244,
                          "ratings_count": 307,
                          "slug": "mistborn-trilogy-2009",
                          "release_year": 2009,
                          "series_names": [
                            "The Mistborn Saga",
                            "The Mistborn Saga: The Original Trilogy"
                          ],
                          "featured_series": {
                            "position": 1.0,
                            "series": {
                              "name": "The Mistborn Saga"
                            }
                          }
                        }
                      },
                      {
                        "document": {
                          "title": "The Final Empire (2 of 3)",
                          "author_names": [
                            "Brandon Sanderson"
                          ],
                          "rating": 4.125,
                          "ratings_count": 8,
                          "slug": "the-final-empire-2-of-3",
                          "release_year": 2014,
                          "series_names": [
                            "The Mistborn Saga"
                          ],
                          "featured_series": {
                            "position": 1.2,
                            "series": {
                              "name": "The Mistborn Saga"
                            }
                          }
                        }
                      },
                      {
                        "document": {
                          "title": "The Final Empire (3 of 3)",
                          "author_names": [
                            "Brandon Sanderson"
                          ],
                          "rating": 4.458333333333333,
                          "ratings_count": 12,
                          "slug": "the-final-empire-3-of-3",
                          "release_year": 2014,
                          "series_names": [
                            "The Mistborn Saga"
                          ],
                          "featured_series": {
                            "position": 1.0,
                            "series": {
                              "name": "The Mistborn Saga"
                            }
                          }
                        }
                      }
                    ]
                  }
                }
              }
            }
            """;

        [Fact]
        public void FinalEmpire_AudibleShape_TakesTheRealBook_NotASplitEditionOrTheTrilogy()
        {
            var hits = HardcoverProvider.Parse(FinalEmpire);
            hits.Select(h => h.Title).Should().Contain("The Final Empire (3 of 3)").And.Contain("Mistborn Trilogy");

            var pick = ScoreMatcher.Pick("The Final Empire: Mistborn, Book 1", "Brandon Sanderson", hits);

            pick!.Url.Should().Be("https://hardcover.app/books/mistborn");
            pick.Count.Should().Be(6484);
            pick.SeriesName.Should().Be("The Mistborn Saga: The Original Trilogy");
            pick.SeriesPosition.Should().Be(1.0);
        }

        [Fact]
        public void ProjectHailMary_SkipsTheSummariesAndTakesTheNovel()
        {
            var hits = HardcoverProvider.Parse(ProjectHailMaryWithAuthor);
            hits.Should().HaveCount(4);
            hits[0].Title.Should().StartWith("SUMMARY AND ANALYSIS", "the recorded order puts commentary first");

            var pick = ScoreMatcher.Pick("Project Hail Mary", "Andy Weir", hits);

            pick!.Url.Should().Be("https://hardcover.app/books/project-hail-mary");
            pick.Count.Should().Be(10387);
            System.Math.Round(pick.Rating!.Value, 1).Should().Be(4.5);
        }

        [Fact]
        public void Beloved_WithAuthorInTheQuery_MatchesNothing_ButTheTitleOnlyPageDoes()
        {
            ScoreMatcher.Pick("Beloved", "Toni Morrison", HardcoverProvider.Parse(BelovedWithAuthor)).Should().BeNull();

            var pick = ScoreMatcher.Pick("Beloved", "Toni Morrison", HardcoverProvider.Parse(BelovedTitleOnly));

            pick!.Url.Should().Be("https://hardcover.app/books/beloved");
            pick.Authors.Should().Contain("Toni Morrison");
            pick.Count.Should().Be(667);
            // Hardcover files Morrison's novel under its own trilogy.
            pick.SeriesName.Should().Be("Beloved Trilogy");
            pick.SeriesPosition.Should().Be(1.0);
        }

        [Fact]
        public void Beloved_ByAnotherAuthor_IsNotConfusedWithMorrisons()
        {
            var pick = ScoreMatcher.Pick("Beloved", "Corinne Michaels", HardcoverProvider.Parse(BelovedTitleOnly));

            pick!.Url.Should().Be("https://hardcover.app/books/beloved-2014");
        }

        [Fact]
        public void DeathsEnd_MatchesThroughTheTranslatorCredit_AndSkipsTheTrilogy()
        {
            var pick = ScoreMatcher.Pick("Death's End", "Cixin Liu", HardcoverProvider.Parse(DeathsEnd));

            pick!.Url.Should().Be("https://hardcover.app/books/deaths-end");
            pick.Count.Should().Be(1953);
            pick.SeriesName.Should().Be("Remembrance of Earth's Past");
            pick.SeriesPosition.Should().Be(3.0);
        }

        [Fact]
        public void DropOfCorruption_MatchesTheLibrarysLongSeriesTitle_AndSkipsTheBoxSet()
        {
            var hits = HardcoverProvider.Parse(DropOfCorruption);
            var pick = ScoreMatcher.Pick("A Drop of Corruption: An Ana and Din Mystery (Shadow of the Leviathan, Book 2)", "Robert Jackson Bennett", hits);

            pick!.Url.Should().Be("https://hardcover.app/books/a-drop-of-corruption");
            // Hardcover files it under the "Ana and Din Mysteries" series (the library title says "Shadow of the Leviathan").
            pick.SeriesName.Should().Be("Ana and Din Mysteries");
            pick.SeriesPosition.Should().Be(2.0);
            hits.Select(h => h.Title).Should().Contain(t => t.StartsWith("Shadow of the Leviathan Collection", System.StringComparison.Ordinal));
        }
    }
}
