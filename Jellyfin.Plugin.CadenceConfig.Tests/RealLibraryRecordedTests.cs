using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Scores;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    /// <summary>
    /// Every title the first real-library refresh (219 books, 2026-12-28) left unmatched, with the Hardcover pages the resolver
    /// actually fetched for it (recorded live with a read:catalog token, de-duplicated by URL). Each case pins the verdict the tuned
    /// matcher reaches on those pages: a confident, verified match, or an honest null (no rated hit of the right book, a compilation,
    /// a volume the catalogue lacks, a derivative-only page).
    /// </summary>
    public class RealLibraryRecordedTests
    {
        [Fact]
        public void Case01_BladeRunner()
        {
            var hits = new ScoreCandidate[]
            {
                new("Do Androids Dream of Electric Sheep?", new[] { "Philip K. Dick" }, 4.00450288184438, 2776, "https://hardcover.app/books/do-androids-dream-of-electric-sheep", "Blade Runner", 1.0, false, true),
                new("Blade Runner 2: The Edge of Human", new[] { "K.W. Jeter" }, 3.166666666666667, 6, "https://hardcover.app/books/blade-runner-2-the-edge-of-human", "Blade Runner", 2.0, false, true),
                new("Blade Runner 3: Replicant Night", new[] { "K.W. Jeter" }, 3.25, 4, "https://hardcover.app/books/blade-runner-3", "Blade Runner", 3.0, false, true),
                new("Blade Runner 4: Eye and Talon", new[] { "K.W. Jeter" }, 2.5, 2, "https://hardcover.app/books/blade-runner-4", "Blade Runner", 4.0, false, true),
                new("Do Androids Dream of Electric Sheep? Omnibus", new[] { "Philip K. Dick", "Tony Parker", "Blond" }, 3.928571428571428, 7, "https://hardcover.app/books/do-androids-dream-of-electric-sheep-omnibus", "Do Androids Dream of Electric Sheep?: Comic Adaptation (Single Issues)", 1.0, false, true),
                new("Blade Runner: A Story of the Future", new[] { "Les Martin", "Philip K. Dick", "Hampton Fancher", "David Peoples" }, 2.0, 4, "https://hardcover.app/books/blade-runner", null, null, false, true),
                new("Blade Runner", new[] { "Philip K. Dick" }, 3.625, 4, "https://hardcover.app/books/blade-runner-1992", null, null, false, true),
                new("Do Androids Dream of Electric Sheep?, Vol. 1", new[] { "Philip K. Dick", "Tony  Parker", "Bill Sienkiewicz" }, 3.25, 6, "https://hardcover.app/books/do-androids-dream-of-electric-sheep-vol-1", "Do Androids Dream of Electric Sheep?: Comic Adaptation (Single Issues)", 1.0, true, true),
            };
            var pick = ScoreMatcher.Pick("Blade Runner", "Philip K. Dick (Blade Runner)", hits);
            pick.Should().BeNull();
        }

        [Fact]
        public void Case02_ICanTMakeThisUp()
        {
            var hits = new ScoreCandidate[]
            {
                new("I Can't Make This Up", new[] { "Kevin  Hart" }, 4.666666666666667, 3, "https://hardcover.app/books/i-cant-make-this-up-2017", null, null, false, true),
                new("I Can't Make This Up", new[] { "Kevin Hart" }, 0.0, 0, "https://hardcover.app/books/i-cant-make-this-up", null, null, false, true),
                new("I Can't Make This Up: Life Lessons", new[] { "Kevin  Hart", "Neil Strauss" }, 4.114864864864865, 74, "https://hardcover.app/books/i-cant-make-this-up-life-lessons", null, null, false, true),
                new("I Can't Make This Up: Life Lessons", new[] { "Kevin Hart" }, 4.375, 4, "https://hardcover.app/books/i-cant-make-this-up-life-lessons-2017", null, null, false, true),
                new("I Can't Make This Up: Life Lessons", new[] { "Neil Strauss - contributor, Kevin Hart" }, 0.0, 0, "https://hardcover.app/books/i-cant-make-this-up-life-lessons-a4f49dbe-3fd5-4339-ac82-979d4241dcd2", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("I Can't Make This Up", "Neil Strauss - contributor, Kevin Hart", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/i-cant-make-this-up-life-lessons");
            pick.Count.Should().Be(74);
        }

        [Fact]
        public void Case03_SamHarrisDiscussesTheMoralLandscape()
        {
            var hits = new ScoreCandidate[]
            {
                new("Tribe of Mentors: Short Life Advice from the Best in the World", new[] { "Timothy Ferriss", "Kaleo Griffith", "Ray Porter", "Samin Nosrat", "Steven Pressfield", "Kyle Maynard", "Terry Crews", "Debbie Millman", "Naval Ravikant", "Matt Ridley", "Bozoma Saint John", "Tim Urban", "Janna Levin", "Ayaan Hirsi Ali", "Graham Duncan", "Mike Maples Jr", "Soman Chainani", "Dita Von Teese", "Jesse Williams", "Dustin Moskovitz", "Richa Chadha", "Max Levchin", "Neil Strauss", "Veronica Belmont", "Patton Oswalt", "Lewis Cantley", "Jerzy Gregorek", "Aniela Gregorek", "Joel Edward McHale", "Ben Stiller", "Anna Holmes", "Andrew Ross Sorkin", "Joseph Gordon-Levitt", "Vitalik Buterin", "Jonathan Sacks", "Julia Galef", "Truia Pitt", "Annie Duke", "Jimmy Fallon", "Esther Perel", "Maria Sharapova", "Adam Robinson", "Josh Waitzkin", "Ann Miura-Ko", "Jason Fried", "Arianna Huffington", "Gary Vaynerchuk", "Tim O'Reilly", "Tom Peters", "Bear Grylls", "Brené Brown", "Leo Babauta", "Mike D.", "Esther Dyson", "Kevin Kelly", "Ashton Kutcher", "Brandon Stanton", "Jerome Jarre", "Fedor Holz", "Eric Ripert", "Sharon Salzberg", "Franklin Leonard", "Peter Guber", "Greg Norman", "Daniel EK", "Strauss Zelnick", "Steve Jurveston", "Tony Hawk", "Liv Boeree", "Mark Bell", "Ed Coan", "Ray Dalio", "Jacqueline Novogratz", "Brian Koppelman", "Stewart Brand", "Sarah Elizabeth Lewis", "Gabor Maté", "Steve Case", "Linda Rottenberg", "Tommy Vietor", "Larry King", "Muna AbuSulayman", "Sam Harris", "Maurice Ashley", "Danny Meyer", "John Arnold", "Mr. Money Mustache", "David Lynch", "Nick Szabo", "Jon Call", "Dara Torres", "Dan Gable", "Caroline Paul", "Darren Aronofsky", "Evan Williams", "Bram Cohen", "Chris Anderson", "Neil Gaiman", "Michael Gervais", "Temple Grandin", "Kelly Slater", "Katrín Tanja Daví∂sdóttir", "Mathew Fraser", "Adam Fisher", "Aisha Tyler", "Laura R. Walker", "Terry Laughlin", "Marc Benioff", "Marie Forleo", "Drew Houston", "Scott Belsky", "Tim McGraw", "Muneeb Ali", "Craig Newmark", "Steven Pinker", "Gretchen Rubin", "Whitney Cummings", "Rick Rubin", "Ryan Shea", "Ben Silbermann", "Vlad Zamfir", "Zooko Wilcox", "Stephanie McMahon", "Petter Attia", "Steve Aoki", "Jim Loehr", "Daniel Negreanu", "Jocko Willink", "Robert Rodríguez", "Kristen Ulmer", "Yuval Noah Harari" }, 4.086956521739131, 69, "https://hardcover.app/books/tribe-of-mentors", null, null, false, true),
                new("The End of Faith: Religion, Terror, and the Future of Reason", new[] { "Sam Harris" }, 3.847107438016529, 121, "https://hardcover.app/books/the-end-of-faith", null, null, false, true),
                new("The Moral Landscape: How Science Can Determine Human Values", new[] { "Sam Harris" }, 3.762135922330097, 103, "https://hardcover.app/books/the-moral-landscape", null, null, false, true),
                new("Islam and the Future of Tolerance: A Dialogue", new[] { "Sam Harris", "Maajid Nawaz" }, 3.976190476190476, 42, "https://hardcover.app/books/islam-and-the-future-of-tolerance-a-dialogue", null, null, false, true),
                new("The Four Horsemen: The Conversation That Sparked an Atheist Revolution", new[] { "Christopher Hitchens", "Richard Dawkins", "Sam Harris", "Daniel C. Dennett", "Stephen Fry" }, 3.84375, 32, "https://hardcover.app/books/the-four-horsemen", null, null, false, true),
                new("Refuting the New Atheists: A Christian Response to Sam Harris, Christopher Hitchens, and Richard Dawkins", new[] { "Douglas Wilson" }, 0.0, 0, "https://hardcover.app/books/refuting-the-new-atheists", null, null, false, true),
                new("The Pink Elephants", new[] { "P.J. Skinner" }, 0.0, 0, "https://hardcover.app/books/the-pink-elephants", "Sam Harris Adventures", 4.0, false, true),
            };
            var pick = ScoreMatcher.Pick("Sam Harris Discusses The Moral Landscape", "Sam Harris", hits);
            pick.Should().BeNull();
        }

        [Fact]
        public void Case04_01Spin()
        {
            var hits = new ScoreCandidate[]
            {
                new("Spin", new[] { "Robert Charles Wilson" }, 4.069246435845214, 491, "https://hardcover.app/books/spin", "Spin", 1.0, false, true),
                new("Spin", new[] { "Patricia Cornwell" }, 2.25, 4, "https://hardcover.app/books/spin-0ada6583-451d-41b0-a539-4eaadc1d0a4a", "Captain Chase", 2.0, false, true),
                new("Spin", new[] { "Rebecca Caprara" }, 4.0, 2, "https://hardcover.app/books/spin-rebecca-caprara", null, null, false, true),
                new("Spin", new[] { "Lamar Giles" }, 3.666666666666667, 6, "https://hardcover.app/books/spin-2019", null, null, false, true),
                new("Spin", new[] { "C.D. Reiss" }, 3.666666666666667, 6, "https://hardcover.app/books/spin-2014", "Corruption", 1.0, false, true),
            };
            var pick = ScoreMatcher.Pick("01 Spin", "Robert Charles Wilson (Spin)", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/spin");
            pick.Count.Should().Be(491);
        }

        [Fact]
        public void Case05_The4HourWorkweekEscape95LiveAnywhereAndJ()
        {
            var hits = new ScoreCandidate[]
            {
                new("The 4-Hour Workweek: Escape 95, Live Anywhere, and Join the New Rich", new[] { "Timothy Ferriss", "Ray Porter" }, 1.0, 1, "https://hardcover.app/books/the-4-hour-workweek-escape-95-live-anywhere-and-join-the-new-rich", null, null, false, true),
                new("The 4-Hour Workweek: Escape 9-5, Live Anywhere, and Join the New Rich", System.Array.Empty<string>(), 0.0, 0, "https://hardcover.app/books/the-4-hour-workweek-1b4523ad-9153-43ff-b1e3-c4da504df4e8", null, null, false, true),
                new("The 4-Hour Workweek: Escape 9-5, Live Anywhere, and Join the New Rich", System.Array.Empty<string>(), 0.0, 0, "https://hardcover.app/books/the-4-hour-workweek-5a405cf8-831b-4d0d-b3cd-ef51465575df", null, null, false, true),
                new("The 4-Hour Work Week: Escape the 9-5, Live Anywhere and Join the New Rich", new[] { "Timothy Ferriss" }, 3.5875, 680, "https://hardcover.app/books/the-4-hour-work-week", null, null, false, true),
                new("The 4-Hour Workweek, Expanded and Updated: Escape 9-5, Live Anywhere, and Join the New Rich", new[] { "James P. Harrison" }, 4.0, 4, "https://hardcover.app/books/the-4-hour-workweek-expanded-and-updated-escape-9-5-live-anywhere-and-join-the-new-rich", null, null, false, true),
                new("The 4-Hour Workweek: Escape 9-5, Live Anywhere, and Join the New Rich (Expanded and Updated) by Timothy Ferriss - A Summary", System.Array.Empty<string>(), 0.0, 0, "https://hardcover.app/books/the-4-hour-workweek-escape-9-5-live-anywhere-and-join-the-new-rich-expanded-and-updated-by-timothy-ferriss-a-summary-escape-9-5-live-anywhere-and-join-the-new-rich-expanded-and-updated-by-timothy-ferriss-a-summary", null, null, false, true),
                new("Secrets of The 4-Hour Workweek - A Companion Audio Interview With Tim Ferriss On His Book, The 4-Hour Workweek: Escape 9-5, Live Anywhere, and Join the New Rich", new[] { "Timothy Ferriss", "Joe Polish" }, 0.0, 0, "https://hardcover.app/books/secrets-of-the-4-hour-workweek-a-companion-audio-interview-with-tim-ferriss-on-his-book-the-4-hour-workweek", null, null, false, true),
                new("The 4-Hour Workweek", new[] { "Matrix Summaries" }, 3.0, 1, "https://hardcover.app/books/the-4-hour-workweek-escape-9-5-live-anywhere-and-join-the-new-rich-expanded-and-updated-by-timothy-ferriss-a-summary", null, null, false, true),
                new("The 4-Hour Workweek", new[] { "Timothy Ferriss" }, 0.0, 0, "https://hardcover.app/books/the-4-hour-workweek-2007", null, null, false, true),
                new("The 4-Hour Workweek", System.Array.Empty<string>(), 0.0, 0, "https://hardcover.app/books/the-4-hour-workweek-771e5a53-f123-4fc7-b77b-27868298db91", null, null, false, true),
                new("The 4-Hour Workweek by Timothy Ferriss | Summary Guide", new[] { "Brainy Books" }, 0.0, 0, "https://hardcover.app/books/the-4-hour-workweek-by-timothy-ferriss-summary-guide", null, null, false, true),
                new("Summary: The 4hour workweek  Timothy Ferriss", new[] { "Must Read Summaries" }, 0.0, 0, "https://hardcover.app/books/summary-the-4hour-workweek-timothy-ferriss", null, null, false, true),
                new("Book Review: The 4-Hour Workweek by Timothy Ferriss", new[] { "50MINUTES.COM," }, 2.0, 1, "https://hardcover.app/books/book-review-the-4-hour-workweek-by-timothy-ferriss", null, null, false, true),
                new("Guide to Timothy Ferriss’s The 4-Hour Workweek by Instaread", new[] { "Instaread" }, 0.0, 0, "https://hardcover.app/books/guide-to-timothy-ferriss-s-the-4-hour-workweek-by-instaread", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("The 4-Hour Workweek: Escape 9-5, Live Anywhere, and Join the New Rich (Expanded and Updated)", "Timothy Ferriss", hits);
            pick.Should().BeNull();
        }

        [Fact]
        public void Case06_TheManWhoMistookHisWifeForAHatAndOtherCl()
        {
            var hits = new ScoreCandidate[]
            {
                new("The Man Who Mistook His Wife for a Hat", new[] { "Oliver Sacks" }, 3.915447154471545, 615, "https://hardcover.app/books/the-man-who-mistook-his-wife-for-a-hat", null, null, false, true),
                new("Awakenings / A Leg to Stand On / The Man Who Mistook his Wife for a Hat / Seeing Voices", new[] { "Oliver Sacks" }, 3.5, 2, "https://hardcover.app/books/awakenings-a-leg-to-stand-on-the-man-who-mistook-his-wife-for-a-hat-seeing-voices", null, null, true, true),
                new("Books by Oliver Sacks: The Man Who Mistook His Wife for a Hat / An Anthropologist on Mars/Musicophilia: Tales of Music and the Brain", System.Array.Empty<string>(), 0.0, 0, "https://hardcover.app/books/books-by-oliver-sacks", null, null, false, true),
                new("An Analysis of Oliver Sacks's The Man Who Mistook His Wife for a Hat and Other Clinical Tales", new[] { "Dario Krpan" }, 0.0, 0, "https://hardcover.app/books/an-analysis-of-oliver-sackss-the-man-who-mistook-his-wife-for-a-hat-and-other-clinical-tales", null, null, false, true),
                new("The Man Who Mistook His Wife for a Hat / Hallucinations / Awakenings", new[] { "Oliver Sacks" }, 0.0, 0, "https://hardcover.app/books/the-man-who-mistook-his-wife-for-a-hat-hallucinations-awakenings", null, null, true, true),
            };
            var pick = ScoreMatcher.Pick("The Man Who Mistook His Wife for a Hat: and Other Clinical Tales", "Oliver Sacks", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/the-man-who-mistook-his-wife-for-a-hat");
            pick.Count.Should().Be(615);
        }

        [Fact]
        public void Case07_01WeAreLegionWeAreBob()
        {
            var hits = new ScoreCandidate[]
            {
                new("We Are Legion", new[] { "Peter Cawdron" }, 0.0, 0, "https://hardcover.app/books/we-are-legion-2015", null, null, false, true),
                new("We Are Legion", new[] { "Robot" }, 0.0, 0, "https://hardcover.app/books/we-are-legion-2019", null, null, false, true),
                new("We are Legion", new[] { "Amy Vaughan" }, 0.0, 0, "https://hardcover.app/books/we-are-legion-2010", null, null, false, true),
                new("We Are Legion", new[] { "Shane Bowen" }, 0.0, 0, "https://hardcover.app/books/we-are-legion-2018", null, null, false, true),
                new("We Are Legion (Book #1): A RealRPG Action Adventure Series", new[] { "Dmitry Dornichev", "Evgeny Fox" }, 4.0, 6, "https://hardcover.app/books/we-are-legion-book-1", "We Are Legion", 1.0, false, true),
                new("We Are Legion (We Are Bob)", new[] { "Dennis E. Taylor" }, 4.229348277293483, 2409, "https://hardcover.app/books/we-are-legion-we-are-bob-2016", "Bobiverse", 1.0, false, true),
            };
            var pick = ScoreMatcher.Pick("01 We Are Legion (We Are Bob)", "Dennis E. Taylor (Bobiverse)", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/we-are-legion-we-are-bob-2016");
            pick.Count.Should().Be(2409);
        }

        [Fact]
        public void Case08_WitchATaleOfTerror()
        {
            var hits = new ScoreCandidate[]
            {
                new("Witch: A Tale of Terror", new[] { "Charles Mackay", "Sam Harris", "Sam Harris" }, 2.666666666666667, 3, "https://hardcover.app/books/witch-a-tale-of-terror", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("Witch: A Tale of Terror", "Charles MacKay, Sam Harris - introduction", hits);
            pick.Should().BeNull();
        }

        [Fact]
        public void Case09_YouOughtToKnowAdamWade()
        {
            var hits = new ScoreCandidate[]
            {
                new("You Ought to Know Adam Wade", new[] { "Adam Wade" }, 3.0, 3, "https://hardcover.app/books/you-ought-to-know-adam-wade", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("You Ought to Know Adam Wade", "Adam Wade", hits);
            pick.Should().BeNull();
        }

        [Fact]
        public void Case10_YouReIt()
        {
            var hits = new ScoreCandidate[]
            {
                new("You're It! On Hiding, Seeking, and Being Found", new[] { "Alan Watts" }, 4.555555555555555, 9, "https://hardcover.app/books/youre-it-on-hiding-seeking-and-being-found", null, null, false, true),
                new("You're It", new[] { "Cleo White" }, 3.25, 4, "https://hardcover.app/books/youre-it-2024", null, null, false, true),
                new("You're It: Crisis, Change, and How to Lead When It Matters Most", new[] { "Leonard J. Marcus", "Eric McNulty", "Joseph M. Henderson", "Barry C. Dorn" }, 0.0, 0, "https://hardcover.app/books/youre-it", null, null, false, true),
                new("Tag You're It", new[] { "Torah Kay" }, 4.0, 1, "https://hardcover.app/books/tag-youre-it-2025", null, null, false, true),
                new("Jinx, You're It", new[] { "Cynthia Eden" }, 0.0, 0, "https://hardcover.app/books/jinx-youre-it", "Trouble for Hire", 3.0, false, true),
                new("You're It!: On Hiding, Seeking, and Being Found", new[] { "Alan Watts" }, 4.0, 1, "https://hardcover.app/books/youre-it-on-hiding-seeking-and-being-found-2009", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("You're It!", "Alan Watts", hits);
            pick.Should().BeNull();
        }

        [Fact]
        public void Case11_ANewScienceOfHeaven()
        {
            var hits = new ScoreCandidate[]
            {
                new("A New Science of Heaven", new[] { "Robert K.G. Temple" }, 5.0, 1, "https://hardcover.app/books/a-new-science-of-heaven-2022", null, null, false, true),
                new("A New Science of Heaven", new[] { "Robert K.G. Temple" }, 0.0, 0, "https://hardcover.app/books/a-new-science-of-heaven", null, null, false, true),
                new("A New Science of Heaven: How the new science of plasma physics is shedding light on spiritual experience", new[] { "Robert K.G. Temple" }, 0.0, 0, "https://hardcover.app/books/a-new-science-of-heaven-how-the-new-science-of-plasma-physics-is-shedding-light-on-spiritual-experience", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("A New Science of Heaven", "Robert Temple", hits);
            pick.Should().BeNull();
        }

        [Fact]
        public void Case12_APeopleSHistoryOfTheUnitedStates1492ToPr()
        {
            var hits = new ScoreCandidate[]
            {
                new("A People's History of the United States", new[] { "Howard Zinn" }, 4.23960880195599, 409, "https://hardcover.app/books/a-peoples-history-of-the-united-states", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("A People's History of the United States: 1492 to Present", "Howard Zinn", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/a-peoples-history-of-the-united-states");
            pick.Count.Should().Be(409);
        }

        [Fact]
        public void Case13_AWholeLife()
        {
            var hits = new ScoreCandidate[]
            {
                new("A Whole Life", new[] { "Robert Seethaler" }, 4.0, 36, "https://hardcover.app/books/a-whole-life", null, null, false, true),
                new("Whole Brain Living: The Anatomy of Choice and the Four Characters That Drive Our Life", new[] { "Jill Bolte Taylor" }, 4.166666666666667, 6, "https://hardcover.app/books/whole-brain-living-the-anatomy-of-choice-and-the-four-characters-that-drive-our-life", null, null, false, true),
                new("The Grain Brain Whole Life Plan: Boost Brain Performance, Lose Weight, and Achieve Optimal Health", new[] { "David Perlmutter", "Kristin Loberg" }, 3.25, 4, "https://hardcover.app/books/the-grain-brain-whole-life-plan", null, null, false, true),
                new("A Crude Look at the Whole: The Science of Complex Systems in Business, Life, and Society", new[] { "John H.  Miller" }, 3.5, 2, "https://hardcover.app/books/a-crude-look-at-the-whole", null, null, false, true),
                new("Whole New You: How Real Food Transforms Your Life, for a Healthier, More Gorgeous You", new[] { "Tia Mowry", "Jessica Porter" }, 0.0, 0, "https://hardcover.app/books/whole-new-you", null, null, false, true),
                new("Sara: My Whole Life Was a Struggle", new[] { "Sakine Cansız", "Janet Biehl" }, 0.0, 0, "https://hardcover.app/books/sara-my-whole-life-was-a-struggle", null, null, false, true),
                new("A Whole Life in Twelve Movies: A Cinematic Journey to a Deeper Spirituality", new[] { "Kathleen Norris", "Gareth Higgins", "James S. J. Martin" }, 0.0, 0, "https://hardcover.app/books/a-whole-life-in-twelve-movies", null, null, false, true),
                new("A Whole Life: A Novel", new[] { "Robert Seethaler", "Charlotte Collins" }, 0.0, 0, "https://hardcover.app/books/a-whole-life-a-novel", null, null, false, true),
                new("On Our Way: Christian Practices for Living a Whole Life", new[] { "Susan Briehl", "Susan R. Briehl" }, 0.0, 0, "https://hardcover.app/books/on-our-way-christian-practices-for-living-a-whole-life", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("A Whole Life", "Sam Peter Jackson", hits);
            pick.Should().BeNull();
        }

        [Fact]
        public void Case14_AlbertCamusThePlagueTheOutsiderMore()
        {
            var hits = new ScoreCandidate[]
            {
                new("The Plague: Novel by Albert Camus", new[] { "Albert Camus" }, 3.75, 6, "https://hardcover.app/books/the-plague-novel-by-albert-camus", null, null, false, true),
                new("The Plague", new[] { "Albert Camus", "Stuart Gilbert" }, 3.95712401055409, 758, "https://hardcover.app/books/the-plague", null, null, false, true),
                new("The Plague, The Fall, Exile and the Kingdom, and Selected Essays", new[] { "Albert Camus", "Stuart Gilbert", "Justin O'Brien", "David Bellos" }, 4.5, 2, "https://hardcover.app/books/the-plague-the-fall-exile-and-the-kingdom-and-selected-essays", null, null, false, true),
                new("The Complete Novels: The Stranger, The Plague, The Fall & A Happy Death", new[] { "Albert Camus" }, 5.0, 1, "https://hardcover.app/books/the-complete-novels-the-stranger-the-plague-the-fall-and-a-happy-death", null, null, true, true),
                new("Camus at Combat: Writing 1944-1947", new[] { "Albert Camus", "Edoardo Ballerini" }, 0.0, 0, "https://hardcover.app/books/camus-at-combat", null, null, false, true),
                new("Mon Cher Amour: The Love Letters of Albert Camus and Maria Casares, 1944-1959", new[] { "Albert Camus", "Sandra Smith", "Cory Stockwell" }, 0.0, 0, "https://hardcover.app/books/mon-cher-amour", null, null, false, true),
                new("Albert Camus", new[] { "Catherine Camus", "Marcelle Mahasela" }, 0.0, 0, "https://hardcover.app/books/albert-camus-2012", null, null, false, true),
                new("La Peste d'Albert Camus", new[] { "Bernard Alluin", "Albert Camus" }, 0.0, 0, "https://hardcover.app/books/la-peste-dalbert-camus", null, null, false, true),
                new("The Stranger", new[] { "Albert Camus", "Matthew Ward" }, 3.972778981581798, 3692, "https://hardcover.app/books/the-stranger", null, null, false, true),
                new("At the Existentialist Café: Freedom, Being, and Apricot Cocktails with Jean-Paul Sartre, Simone de Beauvoir, Albert Camus, Martin Heidegger, Maurice Merleau-Ponty and Others", new[] { "Sarah Bakewell" }, 4.777777777777778, 9, "https://hardcover.app/books/at-the-existentialist-cafe-freedom-being-and-apricot-cocktails-with-jean-paul-sartre-simone-de-beauvoir-albert-camus-martin-heidegger-maurice-merleau-ponty-and-others", null, null, false, true),
                new("Albert Camus / The Outsider", System.Array.Empty<string>(), 3.6, 5, "https://hardcover.app/books/albert-camus-the-outsider", null, null, false, true),
                new("A Life Worth Living: Albert Camus and the Quest for Meaning", new[] { "Robert Zaretsky" }, 4.0, 1, "https://hardcover.app/books/a-life-worth-living", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("Albert Camus: The Plague, The Outsider & More", "Albert Camus", hits);
            pick.Should().BeNull();
        }

        [Fact]
        public void Case15_AtomicHabitsTinyChangesRemarkableResults()
        {
            var hits = new ScoreCandidate[]
            {
                new("Atomic habits: An Easy & Proven Way to Build Good Habits & Break Bad Ones", new[] { "James Clear" }, 4.176322839919625, 2986, "https://hardcover.app/books/atomic-habits", null, null, false, true),
                new("SUMMARY OF ATOMIC HABITS BY JAMES CLEAR : TINY CHANGES, REMARKABLE RESULTS. AN EASY AND PROVEN WAY TO BUILD GOOD HABITS AND BREAK BAD ONES.", new[] { "Podium Press" }, 0.0, 0, "https://hardcover.app/books/summary-of-atomic-habits-by-james-clear-tiny-changes-remarkable-results-an-easy-and-proven-way-to-build-good-habits-and-break-bad-ones", null, null, false, true),
                new("Summary: Atomic Habits by James Clear: An Easy & Proven Way to Build Good Habits & Break Bad Ones. Tiny Changes, Remarkable Results.", new[] { "James Clarence" }, 0.0, 0, "https://hardcover.app/books/summary-atomic-habits-by-james-clear-an-easy-proven-way-to-build-good-habits-break-bad-ones-tiny-changes-remarkable-results", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("Atomic Habits: Tiny Changes, Remarkable Results", "James Clear", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/atomic-habits");
            pick.Count.Should().Be(2986);
        }

        [Fact]
        public void Case16_CapitalUnabridged()
        {
            var hits = new ScoreCandidate[]
            {
                new("Capital: A Critique of Political Economy, Volume 1", new[] { "Karl Marx", "Ernest Mandel", "Ben Fowkes" }, 4.337209302325581, 43, "https://hardcover.app/books/capital", "Capital", 1.0, false, true),
                new("Capital: A Critique of Political Economy, Volume 2", new[] { "Karl Marx", "David Fernbach", "Ernest Mandel" }, 3.571428571428572, 7, "https://hardcover.app/books/capital-volume-2", "Capital", 2.0, false, true),
                new("Capital", new[] { "John Lanchester" }, 3.171875, 32, "https://hardcover.app/books/capital-2012", null, null, false, true),
                new("Capital: A Critique of Political Economy, Volume 3", new[] { "Karl Marx", "David Fernbach", "Ernest Mandel" }, 4.125, 4, "https://hardcover.app/books/capital-a-critique-of-political-economy-volume-3", "Capital", 3.0, false, true),
                new("Capital: A Critique of Political Economy", new[] { "Friedrich Engels" }, 4.0, 1, "https://hardcover.app/books/das-kapital", "Capital", 1.0, true, true),
                new("Abrégé du Capital de Karl Marx", new[] { "Carlo Cafiero", "Editions Ducourt", "James Guillaume" }, 3.875, 4, "https://hardcover.app/books/abrege-du-capital-de-karl-marx", null, null, false, true),
                new("THE CAPITAL - Karl Marx: Volume 1, 2 and 3", new[] { "Karl Marx" }, 0.0, 0, "https://hardcover.app/books/the-capital-karl-marx", "Capital", 1.0, true, true),
                new("O CAPITAL - Karl Marx: Mercadoria, Valor e Mais valia", new[] { "Karl Marx" }, 3.25, 2, "https://hardcover.app/books/o-capital-karl-marx", null, null, false, true),
                new("Breve Introdução ao O Capital de Karl Marx", new[] { "Gilson Dantas" }, 0.0, 0, "https://hardcover.app/books/breve-introducao-ao-o-capital-de-karl-marx", null, null, false, true),
                new("El capital de Karl Marx. Para pequeños", new[] { "Karl Marx", "Liliana Fortuny", "Míriam Martínez Peña" }, 0.0, 0, "https://hardcover.app/books/el-capital-de-karl-marx-para-pequenos", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("Capital (Unabridged)", "Karl Marx, Paul North - editor, Paul Reitter - translator", hits);
            pick.Should().BeNull();
        }

        [Fact]
        public void Case17_DavidAndGoliathUnderdogsMisfitsAndTheArt()
        {
            var hits = new ScoreCandidate[]
            {
                new("David and Goliath", new[] { "Malcolm Gladwell", "Malcolm Gladwell" }, 3.771137026239067, 343, "https://hardcover.app/books/david-and-goliath", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("David and Goliath: Underdogs, Misfits, and the Art of Battling Giants", "Malcolm Gladwell", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/david-and-goliath");
            pick.Count.Should().Be(343);
        }

        [Fact]
        public void Case18_ExhalationStories()
        {
            var hits = new ScoreCandidate[]
            {
                new("Exhalation", new[] { "Ted Chiang" }, 4.297900262467191, 1143, "https://hardcover.app/books/exhalation", null, null, false, true),
                new("\"Exhalation", new[] { "Alexandra Fol" }, 0.0, 0, "https://hardcover.app/books/exhalation-2013", null, null, false, true),
                new("Ted Chiang - Exhalation Stories", new[] { "F. Scott Fitzgerald" }, 4.0, 1, "https://hardcover.app/books/ted-chiang-exhalation-stories", null, null, false, true),
                new("An Exhalation of Dead Things", new[] { "Savannah Slone" }, 0.0, 0, "https://hardcover.app/books/an-exhalation-of-dead-things", null, null, false, true),
                new("Automated Detection of Incomplete Exhalation as an Indirect Detection of Auto-PEEP on Mechanically Ventilated Adults", new[] { "Nyimas Arief" }, 0.0, 0, "https://hardcover.app/books/automated-detection-of-incomplete-exhalation-as-an-indirect-detection-of-auto-peep-on-mechanically-ventilated-adults", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("Exhalation: Stories", "Ted Chiang", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/exhalation");
            pick.Count.Should().Be(1143);
        }

        [Fact]
        public void Case19_GoodOmensAFullCastProductionUnabridged()
        {
            var hits = new ScoreCandidate[]
            {
                new("Good Omens: The Nice and Accurate Prophecies of Agnes Nutter, Witch", new[] { "Neil Gaiman", "Terry Pratchett" }, 4.155120481927711, 2656, "https://hardcover.app/books/good-omens", null, null, false, true),
                new("The Quite Nice and Fairly Accurate Good Omens Script Book", new[] { "Neil Gaiman" }, 4.632352941176471, 34, "https://hardcover.app/books/the-quite-nice-and-fairly-accurate-good-omens-script-book-2019", null, null, false, true),
                new("The Nice and Accurate Good Omens TV Companion", new[] { "Matt Whyman" }, 4.75, 8, "https://hardcover.app/books/the-nice-and-accurate-good-omens-tv-companion", null, null, false, true),
                new("Study Guide: Good Omens by Neil Gaiman and Terry Pratchett", new[] { "SuperSummary" }, 3.5, 2, "https://hardcover.app/books/study-guide-good-omens-by-neil-gaiman-and-terry-pratchett", null, null, false, true),
                new("Good Omens: The Official (and Ineffable) Graphic Novel", new[] { "Terry Pratchett", "Neil Gaiman", "Colleen Doran" }, 5.0, 3, "https://hardcover.app/books/good-omens-the-official-and-ineffable-graphic-novel", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("Good Omens: A Full Cast Production (Unabridged)", "Neil Gaiman, Terry Pratchett", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/good-omens");
            pick.Count.Should().Be(2656);
        }

        [Fact]
        public void Case20_GunsGermsAndSteelTheFateOfHumanSocieties()
        {
            var hits = new ScoreCandidate[]
            {
                new("An Analysis of Jared Diamond's Guns, Germs & Steel: The Fate of Human Societies", new[] { "Riley Quinn (Macat)" }, 0.0, 0, "https://hardcover.app/books/an-analysis-of-jared-diamonds-guns-germs-steel", null, null, false, true),
                new("Guns, Germs, and Steel", new[] { "Frederic P.  Miller", "Agnes F. Vandome", "John McBrewster" }, 4.166666666666667, 3, "https://hardcover.app/books/guns-germs-and-steel-2010", null, null, false, true),
                new("Guns, Germs, and Steel: The Fates of Human Societies", new[] { "Jared Diamond" }, 3.911073825503356, 894, "https://hardcover.app/books/guns-germs-and-steel", "Civilizations Rise and Fall", 1.0, false, true),
                new("Critical Summary of Guns, Germs, and Steel - The Fates of Human Societies by Jared Diamond", new[] { "Dennis Bergot" }, 0.0, 0, "https://hardcover.app/books/critical-summary-of-guns-germs-and-steel-the-fates-of-human-societies-by-jared-diamond", null, null, false, true),
                new("A Macat analysis of Jared Diamond's Guns, Germs, and Steel", new[] { "Riley Quinn (Macat)" }, 0.0, 0, "https://hardcover.app/books/a-macat-analysis-of-jared-diamonds-guns-germs-and-steel", null, null, false, true),
                new("Summary and Analysis of Guns, Germs, and Steel: The Fates of Human Societies: Based on the Book by Jared Diamond", new[] { "Worth Books" }, 0.0, 0, "https://hardcover.app/books/summary-and-analysis-of-guns-germs-and-steel-the-fates-of-human-societies-based-on-the-book-by-jared-diamond", null, null, false, true),
                new("Quicklet on Guns, Germs, and Steel by Jared Diamond", new[] { "Nicole Silvester" }, 0.0, 0, "https://hardcover.app/books/quicklet-on-guns-germs-and-steel-by-jared-diamond", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("Guns, Germs and Steel: The Fate of Human Societies (Unabridged)", "Jared Diamond", hits);
            pick.Should().BeNull();
        }

        [Fact]
        public void Case21_HowCountriesGoBrokeTheBigCycle()
        {
            var hits = new ScoreCandidate[]
            {
                new("How Countries Go Broke", new[] { "Ray Dalio" }, 3.4375, 8, "https://hardcover.app/books/how-countries-go-broke", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("How Countries Go Broke: The Big Cycle", "Ray Dalio", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/how-countries-go-broke");
            pick.Count.Should().Be(8);
        }

        [Fact]
        public void Case22_LettersFromAStoicPenguinClassics()
        {
            var hits = new ScoreCandidate[]
            {
                new("Letters from a Stoic", new[] { "Seneca" }, 4.156424581005586, 179, "https://hardcover.app/books/letters-from-a-stoic", null, null, false, true),
                new("Seneca's Letters from a Stoic", new[] { "Seneca", "Richard Mott Gummere" }, 4.0, 2, "https://hardcover.app/books/senecas-letters-from-a-stoic", null, null, false, true),
                new("Letters from a Stoic", System.Array.Empty<string>(), 5.0, 1, "https://hardcover.app/books/letters-from-a-stoic-540838ae-55e5-44c9-a5be-acf60eae59ad", null, null, false, true),
                new("Stoic Six Pack - Meditations of Marcus Aurelius, Golden Sayings, Fragments and Discourses of Epictetus, Letters From A Stoic and The Enchiridion", new[] { "Marcus Aurelius", "Epictetus", "Seneca", "John Lord", "George Long", "Hastings Crossley", "Richard Mott Gummere", "P.E. Matheson" }, 4.5, 2, "https://hardcover.app/books/stoic-six-pack-meditations-of-marcus-aurelius-golden-sayings-fragments-and-discourses-of-epictetus-letters-from-a-stoic-and-the-enchiridion", null, null, false, true),
                new("The Tao of Seneca: Practical Letters from a Stoic Master, Volume 1", new[] { "Timothy Ferriss" }, 4.5, 2, "https://hardcover.app/books/the-tao-of-seneca-practical-letters-from-a-stoic-master-volume-1", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("Letters from a Stoic: Penguin Classics", "Seneca", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/letters-from-a-stoic");
            pick.Count.Should().Be(179);
        }

        [Fact]
        public void Case23_MeditationsANewTranslation()
        {
            var hits = new ScoreCandidate[]
            {
                new("Meditations", new[] { "Marcus Aurelius", "Martin Hammond", "Albert Wittstock", "عادل مصطفى", "Simone Mooij-Valk", "Diskin Clay" }, 4.168181818181818, 1100, "https://hardcover.app/books/meditations", null, null, false, true),
                new("第一哲学沉思集", new[] { "René Descartes" }, 3.796610169491526, 59, "https://hardcover.app/books/with-selections-from-the-objections-and-replies-1641", "Cambridge Philosophical Texts in Context", null, false, true),
                new("Meditations: The Annotated Edition", new[] { "Marcus Aurelius", "Robin Waterfield" }, 3.944444444444444, 9, "https://hardcover.app/books/meditations-the-annotated-edition", null, null, false, true),
                new("Meditations", new[] { "René Descartes" }, 3.5, 2, "https://hardcover.app/books/meditations-1641", null, null, false, true),
                new("Méditations poétiques et Nouvelles méditations poétiques", new[] { "Alphonse de Lamartine" }, 5.0, 2, "https://hardcover.app/books/meditations-poetiques-et-nouvelles-meditations-poetiques", "Méditations poétiques", 1.0, true, true),
            };
            var pick = ScoreMatcher.Pick("Meditations - A New Translation", "Marcus Aurelius, Gregory Hays/Roger Davis (Narrator)", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/meditations");
            pick.Count.Should().Be(1100);
        }

        [Fact]
        public void Case24_MyMacaroniAndCheeseIsALesbianAlsoSheIsMy()
        {
            var hits = new ScoreCandidate[]
            {
                new("My Macaroni and Cheese Is a Lesbian Also She Is My Lawyer", new[] { "Chuck Tingle", "Georgia Bird" }, 2.5, 2, "https://hardcover.app/books/my-macaroni-and-cheese-is-a-lesbian-also-she-is-my-lawyer", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("My Macaroni and Cheese Is a Lesbian Also She Is My Lawyer (Unabridged)", "Chuck Tingle", hits);
            pick.Should().BeNull();
        }

        [Fact]
        public void Case25_NightRoadKristinHannah()
        {
            var hits = new ScoreCandidate[]
            {
                new("Night Road", new[] { "Kristin Hannah" }, 4.046728971962617, 107, "https://hardcover.app/books/night-road", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("Night Road - Kristin Hannah", "", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/night-road");
            pick.Count.Should().Be(107);
        }

        [Fact]
        public void Case26_OutOfMyLaterYearsUnabridged()
        {
            var hits = new ScoreCandidate[]
            {
                new("Out of My Later Years", new[] { "Albert Einstein" }, 0.0, 0, "https://hardcover.app/books/out-of-my-later-years-the-scientist-philosopher-and-man-portrayed-through-his-own-words", null, null, false, true),
                new("Out of my later years:", System.Array.Empty<string>(), 0.0, 0, "https://hardcover.app/books/out-of-my-later-years-52a4ec50-7b43-4eb4-9bbb-417a4ec7cd09", null, null, false, true),
                new("Out of my later years", new[] { "Albert Einstein" }, 0.0, 0, "https://hardcover.app/books/out-of-my-later-years", null, null, false, true),
                new("Out of My Later Years: The Scientist, Philosopher, and Man Portrayed Through His Own Words", new[] { "Albert Einstein" }, 0.0, 0, "https://hardcover.app/books/out-of-my-later-years-the-scientist-philosopher-and-man-portrayed-through-his-own-words-1950", null, null, false, true),
                new("Colleagues in Genius: Out of My Later Years, Scientific Autobiography, and Nuclear Physics", new[] { "Albert Einstein", "Max Planck", "W. Heisenberg" }, 0.0, 0, "https://hardcover.app/books/colleagues-in-genius", null, null, false, true),
                new("The World As I See It and Out of My Later Years", new[] { "Albert Einstein" }, 0.0, 0, "https://hardcover.app/books/the-world-as-i-see-it-and-out-of-my-later-years", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("Out of My Later Years (Unabridged)", "Albert Einstein", hits);
            pick.Should().BeNull();
        }

        [Fact]
        public void Case27_PrinciplesForDealingWithTheChangingWorld()
        {
            var hits = new ScoreCandidate[]
            {
                new("Principles for Dealing with the Changing World Order: Why Nations Succeed and Fail", new[] { "Ray Dalio" }, 3.979166666666667, 72, "https://hardcover.app/books/principles-for-dealing-with-the-changing-world-order-why-nations-succeed-and-fail", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("Principles for Dealing with the Changing World Order: Why Nations Succeed or Fail", "Ray Dalio", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/principles-for-dealing-with-the-changing-world-order-why-nations-succeed-and-fail");
            pick.Count.Should().Be(72);
        }

        [Fact]
        public void Case28_RadicallyContentBeingSatisfiedInAnEndles()
        {
            var hits = new ScoreCandidate[]
            {
                new("Radically Content", new[] { "Jamie  Varon" }, 4.5, 2, "https://hardcover.app/books/radically-content", null, null, false, true),
                new("Radically Content: Being Satisfied in an Endlessly Dissatisfied World", new[] { "Jamie  Varon" }, 0.0, 0, "https://hardcover.app/books/radically-content-being-satisfied-in-an-endlessly-dissatisfied-world", null, null, false, true),
                new("Content Inc.: How Entrepreneurs Use Content to Build Massive Audiences and Create Radically Successful Businesses", new[] { "Joe Pulizzi" }, 4.0, 1, "https://hardcover.app/books/content-inc-how-entrepreneurs-use-content-to-build-massive-audiences-and-create-radically-successful-businesses", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("Radically Content: Being Satisfied in an Endlessly Dissatisfied World", "Jamie Varon", hits);
            pick.Should().BeNull();
        }

        [Fact]
        public void Case29_TheFourHorsemenTheDiscussionThatSparkedA()
        {
            var hits = new ScoreCandidate[]
            {
                new("The Four Horsemen: The Discussion That Sparked an Atheist Revolution", System.Array.Empty<string>(), 3.0, 1, "https://hardcover.app/books/the-four-horsemen-2d88ab38-7fe6-466d-9c36-12d12c91cf59", null, null, false, true),
                new("The Four Horsemen: The Conversation That Sparked an Atheist Revolution", new[] { "Christopher Hitchens", "Richard Dawkins", "Sam Harris", "Daniel C. Dennett", "Stephen Fry" }, 3.84375, 32, "https://hardcover.app/books/the-four-horsemen", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("The Four Horsemen: The Discussion That Sparked an Atheist Revolution", "Richard Dawkins, Sam Harris, Daniel C. Dennett, Christopher Hitchens, Stephen Fry", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/the-four-horsemen");
            pick.Count.Should().Be(32);
        }

        [Fact]
        public void Case30_TheFourthTurningAnAmericanProphecy()
        {
            var hits = new ScoreCandidate[]
            {
                new("The Fourth Turning: An American Prophecy", new[] { "William Strauss", "Neil Howe" }, 0.0, 0, "https://hardcover.app/books/the-fourth-turning-an-american-prophecy", null, null, false, true),
                new("The Fourth Turning", new[] { "William Strauss", "Neil Howe" }, 3.833333333333333, 30, "https://hardcover.app/books/the-fourth-turning", null, null, false, true),
                new("The Fourth Turning: An American Prophecy - What the Cycles of History Tell Us About America's Next Rendezvous with Destiny", new[] { "William Strauss" }, 0.0, 0, "https://hardcover.app/books/the-fourth-turning-an-american-prophecy-what-the-cycles-of-history-tell-us-about-americas-next-rendezvous-with-destiny", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("The Fourth Turning: An American Prophecy", "William Strauss, Neil Howe", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/the-fourth-turning");
            pick.Count.Should().Be(30);
        }

        [Fact]
        public void Case31_TheFourthTurningIsHereWhatTheSeasonsOfHi()
        {
            var hits = new ScoreCandidate[]
            {
                new("The Fourth Turning Is Here: What the Seasons of History Tell Us about How and When This Crisis Will End", new[] { "Neil Howe" }, 4.333333333333333, 3, "https://hardcover.app/books/the-fourth-turning-is-here-what-the-seasons-of-history-tell-us-about-how-and-when-this-crisis-will-end", null, null, false, true),
                new("The Fourth Turning Is Here:", new[] { "Neil Howe", "Neil Howe" }, 3.9, 10, "https://hardcover.app/books/the-fourth-turning-is-here", null, null, false, true),
                new("SUMMARY: The Fourth Turning Is Here", System.Array.Empty<string>(), 0.0, 0, "https://hardcover.app/books/summary-the-fourth-turning-is-here", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("The Fourth Turning Is Here: What the Seasons of History Tell Us About How and When This Crisis Will End", "Neil Howe", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/the-fourth-turning-is-here");
            pick.Count.Should().Be(10);
        }

        [Fact]
        public void Case32_TheEssentialEckhartTolle()
        {
            var hits = new ScoreCandidate[]
            {
                new("Practicing the Power of Now: Essential Teachings, Meditations, and Exercises from the Power of Now", new[] { "Eckhart Tolle" }, 3.717948717948718, 39, "https://hardcover.app/books/practicing-the-power-of-now", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("The Essential Eckhart Tolle", "Eckhart Tolle", hits);
            pick.Should().BeNull();
        }

        [Fact]
        public void Case33_TheStrangerInternationalEdition()
        {
            var hits = new ScoreCandidate[]
            {
                new("The Stranger", new[] { "Albert Camus", "Matthew Ward" }, 3.972778981581798, 3692, "https://hardcover.app/books/the-stranger", null, null, false, true),
                new("The Stranger", new[] { "Harlan Coben" }, 3.648550724637681, 138, "https://hardcover.app/books/the-stranger-2015", null, null, false, true),
                new("The Stranger", new[] { "Katherine Applegate" }, 3.833333333333333, 51, "https://hardcover.app/books/the-stranger-1997", "Animorphs", 7.0, false, true),
                new("The Stranger", new[] { "Harold Bloom" }, 4.366666666666667, 15, "https://hardcover.app/books/the-stranger-275e942b-d4e4-4c4c-a839-b1b4b5198832", null, null, false, true),
                new("The Stranger", new[] { "Camilla Läckberg" }, 3.681818181818182, 22, "https://hardcover.app/books/the-stranger-2006", "Fjällbacka", 4.0, false, true),
            };
            var pick = ScoreMatcher.Pick("The Stranger: International Edition", "Albert Camus", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/the-stranger");
            pick.Count.Should().Be(3692);
        }

        [Fact]
        public void Case34_TheUnselectedJournalsOfEmmaMLionVol1TheU()
        {
            var hits = new ScoreCandidate[]
            {
                new("The Unselected Journals of Emma M. Lion, Vol. 1", new[] { "Beth Brower" }, 3.938172043010753, 186, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-1", "The Unselected Journals of Emma M. Lion", 1.0, false, true),
                new("The Unselected Journals of Emma M. Lion:, Vol. 2", new[] { "Beth Brower" }, 4.2578125, 128, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-2-una-senorita-muy-poco-victoriana-2019", "The Unselected Journals of Emma M. Lion", 2.0, false, true),
                new("The Unselected Journals of Emma M. Lion, Vol. 3", new[] { "Beth Brower" }, 4.306451612903226, 93, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-3", "The Unselected Journals of Emma M. Lion", 3.0, false, true),
                new("The Unselected Journals of Emma M. Lion, Vol. 4", new[] { "Beth Brower" }, 4.526315789473684, 76, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-4", "The Unselected Journals of Emma M. Lion", 4.0, false, true),
                new("The Unselected Journals of Emma M. Lion, Vol. 6", new[] { "Beth Brower" }, 4.637931034482759, 58, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-6", "The Unselected Journals of Emma M. Lion", 6.0, false, true),
            };
            var pick = ScoreMatcher.Pick("The Unselected Journals of Emma M. Lion: Vol. 1: The Unselected Journals of Emma M. Lion, Book 1", "Beth Brower", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-1");
            pick.Count.Should().Be(186);
        }

        [Fact]
        public void Case35_TheUnselectedJournalsOfEmmaMLionVol2TheU()
        {
            var hits = new ScoreCandidate[]
            {
                new("The Unselected Journals of Emma M. Lion, Vol. 1", new[] { "Beth Brower" }, 3.938172043010753, 186, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-1", "The Unselected Journals of Emma M. Lion", 1.0, false, true),
                new("The Unselected Journals of Emma M. Lion:, Vol. 2", new[] { "Beth Brower" }, 4.2578125, 128, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-2-una-senorita-muy-poco-victoriana-2019", "The Unselected Journals of Emma M. Lion", 2.0, false, true),
                new("The Unselected Journals of Emma M. Lion, Vol. 3", new[] { "Beth Brower" }, 4.306451612903226, 93, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-3", "The Unselected Journals of Emma M. Lion", 3.0, false, true),
                new("The Unselected Journals of Emma M. Lion, Vol. 4", new[] { "Beth Brower" }, 4.526315789473684, 76, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-4", "The Unselected Journals of Emma M. Lion", 4.0, false, true),
                new("The Unselected Journals of Emma M. Lion, Vol. 6", new[] { "Beth Brower" }, 4.637931034482759, 58, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-6", "The Unselected Journals of Emma M. Lion", 6.0, false, true),
            };
            var pick = ScoreMatcher.Pick("The Unselected Journals of Emma M. Lion: Vol. 2: The Unselected Journals of Emma M. Lion, Book 2", "Beth Brower", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-2-una-senorita-muy-poco-victoriana-2019");
            pick.Count.Should().Be(128);
        }

        [Fact]
        public void Case36_TheUnselectedJournalsOfEmmaMLionVol3Unab()
        {
            var hits = new ScoreCandidate[]
            {
                new("The Unselected Journals of Emma M. Lion, Vol. 1", new[] { "Beth Brower" }, 3.938172043010753, 186, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-1", "The Unselected Journals of Emma M. Lion", 1.0, false, true),
                new("The Unselected Journals of Emma M. Lion:, Vol. 2", new[] { "Beth Brower" }, 4.2578125, 128, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-2-una-senorita-muy-poco-victoriana-2019", "The Unselected Journals of Emma M. Lion", 2.0, false, true),
                new("The Unselected Journals of Emma M. Lion, Vol. 3", new[] { "Beth Brower" }, 4.306451612903226, 93, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-3", "The Unselected Journals of Emma M. Lion", 3.0, false, true),
                new("The Unselected Journals of Emma M. Lion, Vol. 4", new[] { "Beth Brower" }, 4.526315789473684, 76, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-4", "The Unselected Journals of Emma M. Lion", 4.0, false, true),
                new("The Unselected Journals of Emma M. Lion, Vol. 6", new[] { "Beth Brower" }, 4.637931034482759, 58, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-6", "The Unselected Journals of Emma M. Lion", 6.0, false, true),
            };
            var pick = ScoreMatcher.Pick("The Unselected Journals of Emma M. Lion: Vol. 3 (Unabridged)", "Beth Brower", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-3");
            pick.Count.Should().Be(93);
        }

        [Fact]
        public void Case37_TheUnselectedJournalsOfEmmaMLionVol4Unab()
        {
            var hits = new ScoreCandidate[]
            {
                new("The Unselected Journals of Emma M. Lion, Vol. 1", new[] { "Beth Brower" }, 3.938172043010753, 186, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-1", "The Unselected Journals of Emma M. Lion", 1.0, false, true),
                new("The Unselected Journals of Emma M. Lion:, Vol. 2", new[] { "Beth Brower" }, 4.2578125, 128, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-2-una-senorita-muy-poco-victoriana-2019", "The Unselected Journals of Emma M. Lion", 2.0, false, true),
                new("The Unselected Journals of Emma M. Lion, Vol. 3", new[] { "Beth Brower" }, 4.306451612903226, 93, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-3", "The Unselected Journals of Emma M. Lion", 3.0, false, true),
                new("The Unselected Journals of Emma M. Lion, Vol. 4", new[] { "Beth Brower" }, 4.526315789473684, 76, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-4", "The Unselected Journals of Emma M. Lion", 4.0, false, true),
                new("The Unselected Journals of Emma M. Lion, Vol. 6", new[] { "Beth Brower" }, 4.637931034482759, 58, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-6", "The Unselected Journals of Emma M. Lion", 6.0, false, true),
            };
            var pick = ScoreMatcher.Pick("The Unselected Journals of Emma M. Lion: Vol. 4 (Unabridged)", "Beth Brower", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-4");
            pick.Count.Should().Be(76);
        }

        [Fact]
        public void Case38_TheUnselectedJournalsOfEmmaMLionVol5Unab()
        {
            var hits = new ScoreCandidate[]
            {
                new("The Unselected Journals of Emma M. Lion, Vol. 1", new[] { "Beth Brower" }, 3.938172043010753, 186, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-1", "The Unselected Journals of Emma M. Lion", 1.0, false, true),
                new("The Unselected Journals of Emma M. Lion:, Vol. 2", new[] { "Beth Brower" }, 4.2578125, 128, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-2-una-senorita-muy-poco-victoriana-2019", "The Unselected Journals of Emma M. Lion", 2.0, false, true),
                new("The Unselected Journals of Emma M. Lion, Vol. 3", new[] { "Beth Brower" }, 4.306451612903226, 93, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-3", "The Unselected Journals of Emma M. Lion", 3.0, false, true),
                new("The Unselected Journals of Emma M. Lion, Vol. 4", new[] { "Beth Brower" }, 4.526315789473684, 76, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-4", "The Unselected Journals of Emma M. Lion", 4.0, false, true),
                new("The Unselected Journals of Emma M. Lion, Vol. 6", new[] { "Beth Brower" }, 4.637931034482759, 58, "https://hardcover.app/books/the-unselected-journals-of-emma-m-lion-vol-6", "The Unselected Journals of Emma M. Lion", 6.0, false, true),
            };
            var pick = ScoreMatcher.Pick("The Unselected Journals of Emma M. Lion: Vol. 5 (Unabridged)", "Beth Brower", hits);
            pick.Should().BeNull();
        }

        [Fact]
        public void Case39_UnleashThePowerWithinPersonalCoachingFro()
        {
            var hits = new ScoreCandidate[]
            {
                new("Unleash the Power Within : Personal Coaching from Anthony Robbins That Will Transform Your Life!", new[] { "Anthony Robbins" }, 0.0, 0, "https://hardcover.app/books/unleash-the-power-within-personal-coaching-from-anthony-robbins-that-will-transform-your-life", null, null, false, true),
                new("Unleash the Power Within: Personal Coaching from Anthony Robbins That Will Transform Your Life!", new[] { "Anthony Robbins" }, 4.0, 1, "https://hardcover.app/books/unleash-the-power-within-personal-coaching-from-anthony-robbins-that-will-transform-your-life-2012", null, null, false, true),
                new("Unleash the Power within", new[] { "Anthony Robbins" }, 0.0, 0, "https://hardcover.app/books/unleash-the-power-within-57013364-988a-48c0-b60d-41f4187d0e9f", null, null, false, true),
                new("Unleash the Power Within: Personal Coaching to Transform Your Life!", new[] { "Tony Robbins" }, 3.333333333333333, 3, "https://hardcover.app/books/unleash-the-power-within", null, null, false, true),
                new("HEALING THE SHADOW - UNLEASH THE POWER WITHIN: Turn Your Biggest Fear into Your Greatest Opportunity", new[] { "K. G. Stiles" }, 0.0, 0, "https://hardcover.app/books/healing-the-shadow-unleash-the-power-within", null, null, false, true),
            };
            var pick = ScoreMatcher.Pick("Unleash the Power Within: Personal Coaching from Anthony Robbins that Will Transform Your Life!", "Tony Robbins", hits);
            pick.Should().BeNull();
        }

        [Fact]
        public void Case40_ShōgunPartOne()
        {
            var hits = new ScoreCandidate[]
            {
                new("Shōgun", new[] { "James Clavell" }, 4.328057553956834, 695, "https://hardcover.app/books/shogun", "Asian Saga: Chronological Order", 1.0, false, true),
                new("Shōgun: Part One", new[] { "James Clavell" }, 4.450704225352113, 71, "https://hardcover.app/books/shogun-part-one-1975", "Asian Saga: Chronological Order", 1.1, false, true),
                new("Shōgun: Part Two", new[] { "James Clavell", "Ralph Lister" }, 4.4375, 40, "https://hardcover.app/books/shogun-part-two", "Asian Saga: Chronological Order", 1.2, false, true),
                new("One Piece, Vol. 104 : Shogun of Wano, Kozuki Momonosuke", new[] { "Eiichiro Oda", "Eiichiro Oda", "Eiichiro Oda", "Stephen Paul", "Alexis Kirsch" }, 4.580645161290323, 31, "https://hardcover.app/books/one-piece-vol-104-shogun-of-wano-kozuki-momonosuke", "One Piece", 104.0, false, true),
                new("A Brief History of Japan: Samurai, Shogun and Zen: The Extraordinary Story of the Land of the Rising Sun", new[] { "Jonathan Clements" }, 3.958333333333333, 24, "https://hardcover.app/books/a-brief-history-of-japan", "A Brief History of Asia", null, false, true),
            };
            var pick = ScoreMatcher.Pick("Shōgun, Part One", "James Clavell", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/shogun");
            pick.Count.Should().Be(695);
        }

        [Fact]
        public void Case41_GeorgeOrwellS1984()
        {
            var hits = new ScoreCandidate[]
            {
                new("1984", new[] { "George Orwell", "Peter Hobley Davison", "Shepard Fairey" }, 4.253753401520128, 10657, "https://hardcover.app/books/1984", null, null, false, true),
                new("1984 / Animal Farm", new[] { "George Orwell" }, 4.234991423670669, 583, "https://hardcover.app/books/1984-animal-farm-1945", null, null, true, true),
                new("Nineteen Eighty-Four: The Graphic Novel", new[] { "Fido Nesti", "George Orwell" }, 4.321428571428571, 42, "https://hardcover.app/books/nineteen-eighty-four-the-graphic-novel-2020", null, null, false, true),
                new("1984 (Xavier Coste Graphic Novel)", new[] { "Xavier  Coste", "Xavier  Coste", "George Orwell" }, 3.7, 10, "https://hardcover.app/books/1984-xavier-coste-graphic-novel", null, null, false, true),
                new("Prince and the Purple Rain Era Studio Sessions: 1983 and 1984", new[] { "Duane Tudahl", "Ahmir \"Questlove\" Thompson" }, 4.6, 5, "https://hardcover.app/books/prince-and-the-purple-rain-era-studio-sessions", "Prince Studio Sessions", 1.0, false, true),
            };
            var pick = ScoreMatcher.Pick("George Orwell’s 1984", "George Orwell, Joe White - adaptation", hits);
            pick!.Url.Should().Be("https://hardcover.app/books/1984");
            pick.Count.Should().Be(10657);
        }
    }
}
