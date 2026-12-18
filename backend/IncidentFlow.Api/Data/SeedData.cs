// The demo company: every department and every employee the seeder inserts
// into an empty database. This file is pure DATA - no database code lives
// here at all, that is DatabaseSeeder.cs's job. Keeping the two apart means
// you can edit the company roster below without touching any EF Core code.
//
// The org chart is modelled on a large tech company (think Google): a handful
// of product areas that build things, a set of central corporate functions,
// and the campus operations crew. The point of all this for IncidentFlow is
// routing and escalation:
//   - WHO owns an incident? When the production database falls over, that is
//     the backend engineers and SREs in Cloud / Core Systems - not the
//     accountants in Finance, even though both are "employees".
//   - WHO do you escalate it to? Every department has people at LEAD level
//     and above (tech leads, managers, directors, VPs and the C-suite), so
//     a serious outage always has a senior owner to hand it to.
using IncidentFlow.Api.Entities;

namespace IncidentFlow.Api.Data;

// Small throwaway "shapes" for the rows below. A record with no body is just
// a compact way to declare a read-only data holder.
public record DepartmentSeed(string Code, string Name, DepartmentKind Kind, string Description);

public record EmployeeSeed(
    string Name,
    string Email,
    string JobTitle,
    Seniority Seniority,
    EmploymentType EmploymentType,
    string DepartmentCode
);

// ---- Shapes for the demo incidents further down -----------------------
//
// Every timestamp here is written as "how many minutes ago", never as a
// fixed date. That is the whole trick that keeps the demo data looking
// alive: the seeder turns these into real timestamps relative to the moment
// it runs, so an incident described as 8 minutes old is 8 minutes old today,
// next week and next month. Hard-coded dates would read as months old by the
// time anyone looked, every SLA clock would show as breached, and the board
// would look abandoned rather than busy.

public record IncidentTaskSeed(string Title, IncidentTaskStatus Status, string? AssigneeEmail);

public record IncidentCommentSeed(string AuthorEmail, string Body, int MinutesAgo);

public record IncidentActivitySeed(string UserEmail, string Message, int MinutesAgo);

public record IncidentSeed(
    string Title,
    string Description,
    Severity Severity,
    IncidentStatus Status,
    string DepartmentCode,
    string CreatedByEmail,
    int CreatedMinutesAgo,
    // Null means nobody has acknowledged it - which is what leaves the SLA
    // clock running, and what makes an overdue incident show as breached.
    int? AcknowledgedMinutesAgo,
    string? AcknowledgedByEmail,
    int? ResolvedMinutesAgo,
    int? EscalatedMinutesAgo,
    string? CommanderEmail,
    string[] ParticipantEmails,
    IncidentTaskSeed[] Tasks,
    IncidentCommentSeed[] Comments,
    IncidentActivitySeed[] Activity
);

public static class SeedData
{
    // Every seeded employee gets this same password, so you can log in as
    // any of them while developing: e.g. marcus.webb@example.com with the
    // password below. That is fine for a throwaway demo database and a
    // terrible idea in production - which is exactly why employee seeding
    // can be switched off with Seed__DemoEmployees=false (see Program.cs).
    public const string DemoPassword = "incidentflow123";

    // ---- The 14 departments --------------------------------------------
    public static readonly DepartmentSeed[] Departments =
    [
        // Product areas: the teams that actually build and run the products.
        new("KI", "Knowledge & Information", DepartmentKind.PRODUCT_AREA,
            "Search, Maps, News, Assistant and Geo products."),
        new("ADS", "Ads & Commerce", DepartmentKind.PRODUCT_AREA,
            "Google Ads, AdSense, AdMob, Shopping and enterprise advertising platforms."),
        new("CLOUD", "Google Cloud", DepartmentKind.PRODUCT_AREA,
            "GCP infrastructure, Workspace, enterprise AI and data analytics."),
        new("PLATFORMS", "Platforms & Devices", DepartmentKind.PRODUCT_AREA,
            "Android, Chrome, ChromeOS, Play, Pixel, Nest and Fitbit."),
        new("DEEPMIND", "Google DeepMind & Research", DepartmentKind.PRODUCT_AREA,
            "Foundation models, machine learning research, quantum computing and science AI."),
        new("YOUTUBE", "YouTube", DepartmentKind.PRODUCT_AREA,
            "Video streaming, YouTube Music, YouTube TV and creator monetization."),
        new("CORE", "Core Systems & Experiences", DepartmentKind.PRODUCT_AREA,
            "Developer infrastructure, internal tools and the shared foundations every other team runs on."),

        // Corporate functions: the central teams supporting the product areas.
        new("LEGAL", "Global Affairs & Legal", DepartmentKind.CORPORATE_FUNCTION,
            "Corporate law, IP, regulatory compliance, government relations and public policy."),
        new("FINANCE", "Finance & Corporate Development", DepartmentKind.CORPORATE_FUNCTION,
            "Accounting, FP&A, investor relations, tax, treasury and M&A."),
        new("PEOPLEOPS", "People Operations", DepartmentKind.CORPORATE_FUNCTION,
            "Recruiting, compensation and benefits, employee relations and learning & development."),
        new("MARKETING", "Global Marketing", DepartmentKind.CORPORATE_FUNCTION,
            "Brand strategy, product marketing, creative direction and consumer insights."),
        new("GBO", "Global Business Organization", DepartmentKind.CORPORATE_FUNCTION,
            "Global sales, strategic partnerships, customer support and business operations."),
        new("REWS", "Real Estate & Workplace Services", DepartmentKind.CORPORATE_FUNCTION,
            "Campus architecture, sustainability, transport, physical security and on-site amenities."),

        // Campus operations: the contracted crew who keep the buildings running.
        new("CAMPUS", "Campus Operations & Hospitality", DepartmentKind.CAMPUS_OPERATIONS,
            "Culinary, facilities, transport and on-site health teams staffing the campus day to day."),
    ];

    // ---- The 75 employees ------------------------------------------------
    // Grouped by department, and within each department listed from the most
    // senior person down, so the file reads like an org chart. Deliberately
    // lopsided towards engineering, and towards CLOUD and CORE in particular:
    // those are the teams an infrastructure incident actually lands on, so
    // there have to be enough of them - at every level - to hand work to.
    //
    // Job titles and seniority levels are kept consistent on purpose: if the
    // title says "Senior" the level is SENIOR, a "Tech Lead" is LEAD, and
    // the plain titles ("Backend Software Engineer") are MID. Note that
    // "Product Manager" and "Technical Program Manager" are NOT management
    // levels despite the word in the title - they are individual
    // contributors, so they sit at MID/SENIOR, not MANAGER.
    //
    // Each row links to its department by Code, and the seeder refuses to
    // start if a code here does not match a department above.
    public static readonly EmployeeSeed[] Employees =
    [
        // ---- Google Cloud (10) - the usual owners of a database/infra
        // incident, so this is the deepest bench in the company.
        new("Catherine Lemaire", "catherine.lemaire@example.com", "VP of Engineering, Google Cloud", Seniority.VP, EmploymentType.FTE, "CLOUD"),
        new("Olivia Brennan", "olivia.brennan@example.com", "Engineering Manager, Cloud Infrastructure", Seniority.MANAGER, EmploymentType.FTE, "CLOUD"),
        new("Evelyn Shaw", "evelyn.shaw@example.com", "Tech Lead, Cloud Databases", Seniority.LEAD, EmploymentType.FTE, "CLOUD"),
        new("Kenji Mori", "kenji.mori@example.com", "Senior Software Engineer", Seniority.SENIOR, EmploymentType.FTE, "CLOUD"),
        new("Daniel Okonkwo", "daniel.okonkwo@example.com", "Database Reliability Engineer", Seniority.MID, EmploymentType.FTE, "CLOUD"),
        new("Priya Raghavan", "priya.raghavan@example.com", "Site Reliability Engineer", Seniority.MID, EmploymentType.FTE, "CLOUD"),
        new("Marcus Webb", "marcus.webb@example.com", "Backend Software Engineer", Seniority.MID, EmploymentType.FTE, "CLOUD"),
        new("Aisha Bello", "aisha.bello@example.com", "Technical Program Manager", Seniority.MID, EmploymentType.FTE, "CLOUD"),
        new("Tomas Rivera", "tomas.rivera@example.com", "Product Manager", Seniority.MID, EmploymentType.FTE, "CLOUD"),
        new("Lena Fischer", "lena.fischer@example.com", "Cloud Sales Engineer", Seniority.MID, EmploymentType.FTE, "CLOUD"),

        // ---- Core Systems & Experiences (11) - shared infrastructure and
        // internal tools, and where the CTO sits.
        new("Sanjay Iyer", "sanjay.iyer@example.com", "Chief Technology Officer", Seniority.EXECUTIVE, EmploymentType.FTE, "CORE"),
        new("Charles Nwosu", "charles.nwosu@example.com", "Director of Engineering, Core Systems", Seniority.DIRECTOR, EmploymentType.FTE, "CORE"),
        new("Sophie Marchand", "sophie.marchand@example.com", "Engineering Manager, Developer Infrastructure", Seniority.MANAGER, EmploymentType.FTE, "CORE"),
        new("Abigail Turner", "abigail.turner@example.com", "Tech Lead, Storage Infrastructure", Seniority.LEAD, EmploymentType.FTE, "CORE"),
        new("Hiroshi Tanaka", "hiroshi.tanaka@example.com", "Staff Software Engineer, Distributed Storage", Seniority.STAFF, EmploymentType.FTE, "CORE"),
        new("Mateo Herrera", "mateo.herrera@example.com", "Senior Site Reliability Engineer", Seniority.SENIOR, EmploymentType.FTE, "CORE"),
        new("Elena Petrova", "elena.petrova@example.com", "Site Reliability Engineer", Seniority.MID, EmploymentType.FTE, "CORE"),
        new("Samuel Adeyemi", "samuel.adeyemi@example.com", "Backend Software Engineer", Seniority.MID, EmploymentType.FTE, "CORE"),
        new("Nora Lindqvist", "nora.lindqvist@example.com", "Developer Infrastructure Engineer", Seniority.MID, EmploymentType.FTE, "CORE"),
        new("Victor Chang", "victor.chang@example.com", "Security & Privacy Engineer", Seniority.MID, EmploymentType.FTE, "CORE"),
        new("Dev Patel", "dev.patel@example.com", "IT Helpdesk Technician", Seniority.JUNIOR, EmploymentType.TVC, "CORE"),

        // ---- Knowledge & Information (5) - Search, Maps, News, Assistant.
        new("Helena Voss", "helena.voss@example.com", "Engineering Manager, Search", Seniority.MANAGER, EmploymentType.FTE, "KI"),
        new("Omar Haddad", "omar.haddad@example.com", "Search Backend Engineer", Seniority.MID, EmploymentType.FTE, "KI"),
        new("Yuki Nakamura", "yuki.nakamura@example.com", "Data Scientist", Seniority.MID, EmploymentType.FTE, "KI"),
        new("Raj Malhotra", "raj.malhotra@example.com", "Product Manager, Maps", Seniority.MID, EmploymentType.FTE, "KI"),
        new("Clara Dubois", "clara.dubois@example.com", "UX Researcher", Seniority.MID, EmploymentType.FTE, "KI"),

        // ---- Ads & Commerce (6).
        new("Gabriel Santos", "gabriel.santos@example.com", "Director, Ads & Commerce", Seniority.DIRECTOR, EmploymentType.FTE, "ADS"),
        new("Fatima Al-Mansouri", "fatima.almansouri@example.com", "Tech Lead, Ads Serving", Seniority.LEAD, EmploymentType.FTE, "ADS"),
        new("Felix Brandt", "felix.brandt@example.com", "Backend Software Engineer, Ads Serving", Seniority.MID, EmploymentType.FTE, "ADS"),
        new("Mei-Ling Chen", "meiling.chen@example.com", "Quantitative Analyst", Seniority.MID, EmploymentType.FTE, "ADS"),
        new("Patrick Donnelly", "patrick.donnelly@example.com", "Account Executive", Seniority.MID, EmploymentType.FTE, "ADS"),
        new("Sofia Castellanos", "sofia.castellanos@example.com", "Product Marketing Manager", Seniority.MID, EmploymentType.FTE, "ADS"),

        // ---- Platforms & Devices (5) - Android, Chrome, Pixel, Nest.
        new("Derek Lawson", "derek.lawson@example.com", "Director of Engineering, Devices", Seniority.DIRECTOR, EmploymentType.FTE, "PLATFORMS"),
        new("Haruto Sato", "haruto.sato@example.com", "Android Platform Engineer", Seniority.MID, EmploymentType.FTE, "PLATFORMS"),
        new("Bianca Rossi", "bianca.rossi@example.com", "Silicon Design Engineer", Seniority.MID, EmploymentType.FTE, "PLATFORMS"),
        new("Kwame Asante", "kwame.asante@example.com", "Embedded Systems Engineer", Seniority.MID, EmploymentType.FTE, "PLATFORMS"),
        new("Julia Hoffmann", "julia.hoffmann@example.com", "UX Designer", Seniority.MID, EmploymentType.FTE, "PLATFORMS"),

        // ---- Google DeepMind & Research (6).
        new("Yusuf Demir", "yusuf.demir@example.com", "Director of Research", Seniority.DIRECTOR, EmploymentType.FTE, "DEEPMIND"),
        new("Ingrid Weber", "ingrid.weber@example.com", "Senior Research Scientist", Seniority.SENIOR, EmploymentType.FTE, "DEEPMIND"),
        new("Anika Sharma", "anika.sharma@example.com", "Research Scientist", Seniority.MID, EmploymentType.FTE, "DEEPMIND"),
        new("Pavel Novak", "pavel.novak@example.com", "Machine Learning Engineer", Seniority.MID, EmploymentType.FTE, "DEEPMIND"),
        new("Chiara Bianchi", "chiara.bianchi@example.com", "AI Infrastructure Engineer", Seniority.MID, EmploymentType.FTE, "DEEPMIND"),
        new("Rosa Delgado", "rosa.delgado@example.com", "Data Labeling Specialist", Seniority.JUNIOR, EmploymentType.TVC, "DEEPMIND"),

        // ---- YouTube (6).
        new("Adaeze Okoro", "adaeze.okoro@example.com", "VP of Product, YouTube", Seniority.VP, EmploymentType.FTE, "YOUTUBE"),
        new("Noah Blackwood", "noah.blackwood@example.com", "Senior Software Engineer", Seniority.SENIOR, EmploymentType.FTE, "YOUTUBE"),
        new("Tiana Brooks", "tiana.brooks@example.com", "Video Streaming Backend Engineer", Seniority.MID, EmploymentType.FTE, "YOUTUBE"),
        new("Luis Fernandez", "luis.fernandez@example.com", "Site Reliability Engineer", Seniority.MID, EmploymentType.FTE, "YOUTUBE"),
        new("Hannah Kim", "hannah.kim@example.com", "Product Manager, Creator Monetization", Seniority.MID, EmploymentType.FTE, "YOUTUBE"),
        new("Andre Kowalski", "andre.kowalski@example.com", "Content Moderation Specialist", Seniority.JUNIOR, EmploymentType.TVC, "YOUTUBE"),

        // ---- Global Affairs & Legal (4).
        new("Diane Kowalczyk", "diane.kowalczyk@example.com", "Director of Legal Affairs", Seniority.DIRECTOR, EmploymentType.FTE, "LEGAL"),
        new("Margaret Whitfield", "margaret.whitfield@example.com", "Corporate Counsel", Seniority.MID, EmploymentType.FTE, "LEGAL"),
        new("Ahmed Farouk", "ahmed.farouk@example.com", "Regulatory Compliance Specialist", Seniority.MID, EmploymentType.FTE, "LEGAL"),
        new("Rebecca Stern", "rebecca.stern@example.com", "Public Policy Manager", Seniority.MID, EmploymentType.FTE, "LEGAL"),

        // ---- Finance & Corporate Development (5) - the people who should
        // NOT be pulled into a failed-database incident, however senior.
        new("Gordon Blake", "gordon.blake@example.com", "Chief Financial Officer", Seniority.EXECUTIVE, EmploymentType.FTE, "FINANCE"),
        new("Robert Kinsley", "robert.kinsley@example.com", "Senior Finance Director", Seniority.DIRECTOR, EmploymentType.FTE, "FINANCE"),
        new("Jonathan Pierce", "jonathan.pierce@example.com", "Financial Analyst, FP&A", Seniority.MID, EmploymentType.FTE, "FINANCE"),
        new("Keiko Yamamoto", "keiko.yamamoto@example.com", "Senior Accountant", Seniority.SENIOR, EmploymentType.FTE, "FINANCE"),
        new("Natalie Dupont", "natalie.dupont@example.com", "Corporate Development Associate", Seniority.JUNIOR, EmploymentType.FTE, "FINANCE"),

        // ---- People Operations (4).
        new("Amara Nwachukwu", "amara.nwachukwu@example.com", "Director of People Operations", Seniority.DIRECTOR, EmploymentType.FTE, "PEOPLEOPS"),
        new("Carmen Ortiz", "carmen.ortiz@example.com", "Technical Recruiter", Seniority.MID, EmploymentType.FTE, "PEOPLEOPS"),
        new("Oliver Grant", "oliver.grant@example.com", "People Partner", Seniority.MID, EmploymentType.FTE, "PEOPLEOPS"),
        new("Zanele Dlamini", "zanele.dlamini@example.com", "Learning & Development Specialist", Seniority.MID, EmploymentType.FTE, "PEOPLEOPS"),

        // ---- Global Marketing (3).
        new("Lucia Moretti", "lucia.moretti@example.com", "Senior Marketing Director", Seniority.DIRECTOR, EmploymentType.FTE, "MARKETING"),
        new("Emma Lindgren", "emma.lindgren@example.com", "Brand Strategy Manager", Seniority.MID, EmploymentType.FTE, "MARKETING"),
        new("Hugo Martins", "hugo.martins@example.com", "Consumer Insights Analyst", Seniority.MID, EmploymentType.FTE, "MARKETING"),

        // ---- Global Business Organization (3).
        new("Henrik Dahl", "henrik.dahl@example.com", "Senior Director, Global Sales", Seniority.DIRECTOR, EmploymentType.FTE, "GBO"),
        new("Sandra Yeboah", "sandra.yeboah@example.com", "Customer Support Lead", Seniority.LEAD, EmploymentType.FTE, "GBO"),
        new("Thomas Reinhardt", "thomas.reinhardt@example.com", "Business Development Manager", Seniority.MID, EmploymentType.FTE, "GBO"),

        // ---- Real Estate & Workplace Services (3).
        new("Grace Okafor", "grace.okafor@example.com", "Workplace Services Director", Seniority.DIRECTOR, EmploymentType.FTE, "REWS"),
        new("Ana Moreira", "ana.moreira@example.com", "Workplace Operations Manager", Seniority.MANAGER, EmploymentType.FTE, "REWS"),
        new("Ibrahim Keita", "ibrahim.keita@example.com", "Facilities Maintenance Technician", Seniority.JUNIOR, EmploymentType.TVC, "REWS"),

        // ---- Campus Operations & Hospitality (4) - mostly contractors.
        new("Miguel Ferreira", "miguel.ferreira@example.com", "Campus Services Director", Seniority.DIRECTOR, EmploymentType.FTE, "CAMPUS"),
        new("Giulia Ferraro", "giulia.ferraro@example.com", "Executive Chef", Seniority.LEAD, EmploymentType.TVC, "CAMPUS"),
        new("Paulo Silva", "paulo.silva@example.com", "Shuttle Fleet Dispatcher", Seniority.MID, EmploymentType.TVC, "CAMPUS"),
        new("Nadia Rahman", "nadia.rahman@example.com", "On-Site Physical Therapist", Seniority.MID, EmploymentType.TVC, "CAMPUS"),
    ];
    // ---- The demo incident board ---------------------------------------
    //
    // Eight incidents covering every combination the UI has something to say
    // about, so a fresh database looks like a real Tuesday afternoon rather
    // than an empty list:
    //
    //   - one CRITICAL that nobody acknowledged in time  -> breached SLA badge
    //   - one HIGH still inside its budget               -> counting down
    //   - two being actively worked                      -> INVESTIGATING
    //   - two already closed                             -> RESOLVED
    //   - severities from LOW to CRITICAL, across six different departments
    //
    // Tasks, comments and activity are seeded along with each one, because an
    // incident page with an empty discussion and no history does not show
    // what the app actually does.
    public static readonly IncidentSeed[] DemoIncidents =
    [
        // ---- 1. The breach. CRITICAL gets 15 minutes to be acknowledged
        // (see Common/SlaPolicy.cs) and this one is 38 minutes old with
        // nobody having taken it, so the list shows it with a pulsing red
        // "SLA breached" badge.
        new(
            "Checkout API returning 502s for EU card payments",
            "Roughly 18% of card authorisations in europe-west1 are failing with a 502 from the "
                + "payments gateway. Started right after the 14:05 ads-serving deploy. Revenue impact "
                + "is live and ongoing.",
            Severity.CRITICAL,
            IncidentStatus.OPEN,
            "ADS",
            "felix.brandt@example.com",
            CreatedMinutesAgo: 38,
            AcknowledgedMinutesAgo: null,
            AcknowledgedByEmail: null,
            ResolvedMinutesAgo: null,
            EscalatedMinutesAgo: 21,
            CommanderEmail: null,
            ParticipantEmails:
            [
                "felix.brandt@example.com",
                "fatima.almansouri@example.com",
                "gabriel.santos@example.com",
            ],
            Tasks:
            [
                new("Confirm the blast radius from the gateway dashboards", IncidentTaskStatus.DONE,
                    "felix.brandt@example.com"),
                new("Diff the 14:05 deploy against the last known good build", IncidentTaskStatus.IN_PROGRESS,
                    "fatima.almansouri@example.com"),
                new("Prepare a rollback and get it approved", IncidentTaskStatus.TODO,
                    "gabriel.santos@example.com"),
                new("Draft the merchant-facing status note", IncidentTaskStatus.TODO, null),
            ],
            Comments:
            [
                new("felix.brandt@example.com",
                    "502s started at 14:07, two minutes after the deploy went out. Error rate is holding "
                        + "at about 18% of EU card traffic.", 36),
                new("fatima.almansouri@example.com",
                    "Looking at the diff now. The only payments-adjacent change is the connection pool "
                        + "timeout drop from 30s to 5s.", 24),
                new("gabriel.santos@example.com",
                    "Nobody has acknowledged this yet and we are past the 15 minute mark. I am pulling in "
                        + "the serving leads.", 21),
            ],
            Activity:
            [
                new("felix.brandt@example.com", "created the incident", 38),
                new("fatima.almansouri@example.com", "joined the incident", 25),
                new("gabriel.santos@example.com", "escalated the incident to Ads & Commerce leadership", 21),
                new("fatima.almansouri@example.com",
                    "changed task status: Diff the 14:05 deploy against the last known good build -> IN_PROGRESS", 20),
            ]
        ),

        // ---- 2. Fresh and still inside its budget. HIGH gets 60 minutes,
        // and this is 9 minutes old, so the badge reads as a blue countdown.
        new(
            "Search autocomplete latency spike across APAC",
            "p99 latency on the autocomplete endpoint has gone from 80ms to 340ms for traffic served out "
                + "of asia-southeast1. No errors, just slow enough that suggestions arrive after people "
                + "have finished typing.",
            Severity.HIGH,
            IncidentStatus.OPEN,
            "KI",
            "omar.haddad@example.com",
            CreatedMinutesAgo: 9,
            AcknowledgedMinutesAgo: null,
            AcknowledgedByEmail: null,
            ResolvedMinutesAgo: null,
            EscalatedMinutesAgo: null,
            CommanderEmail: null,
            ParticipantEmails: ["omar.haddad@example.com"],
            Tasks:
            [
                new("Check whether the regional cache warmed after the index push", IncidentTaskStatus.IN_PROGRESS,
                    "omar.haddad@example.com"),
                new("Compare p99 against the same hour last week", IncidentTaskStatus.TODO, null),
            ],
            Comments:
            [
                new("omar.haddad@example.com",
                    "Opening this early rather than waiting for it to get worse. Only APAC is affected, "
                        + "US and EU look normal.", 8),
            ],
            Activity:
            [
                new("omar.haddad@example.com", "created the incident", 9),
                new("omar.haddad@example.com",
                    "changed task status: Check whether the regional cache warmed after the index push -> IN_PROGRESS", 6),
            ]
        ),

        // ---- 3. A quiet LOW one, to show the board is not all on fire. LOW
        // gets a 24 hour budget, so two hours in it is comfortably fine.
        new(
            "Badge readers offline in Building 43 north entrance",
            "Both badge readers at the north entrance stopped responding this morning. Security is "
                + "letting people through manually, so nobody is locked out, but the entry log has a gap.",
            Severity.LOW,
            IncidentStatus.OPEN,
            "CAMPUS",
            "paulo.silva@example.com",
            CreatedMinutesAgo: 126,
            AcknowledgedMinutesAgo: null,
            AcknowledgedByEmail: null,
            ResolvedMinutesAgo: null,
            EscalatedMinutesAgo: null,
            CommanderEmail: null,
            ParticipantEmails: ["paulo.silva@example.com", "ibrahim.keita@example.com"],
            Tasks:
            [
                new("Power-cycle the door controller in the riser closet", IncidentTaskStatus.TODO,
                    "ibrahim.keita@example.com"),
            ],
            Comments:
            [
                new("ibrahim.keita@example.com",
                    "I can get to the riser closet after the 16:00 contractor walk-through.", 70),
            ],
            Activity: [new("paulo.silva@example.com", "created the incident", 126)]
        ),

        // ---- 4. The showpiece. Acknowledged quickly, commander assigned,
        // five tasks at three different stages, a real conversation and a
        // full activity trail - this is the page worth screenshotting.
        new(
            "Cloud SQL primary failing over repeatedly in us-east1",
            "The primary instance behind the Workspace metadata store has failed over four times in "
                + "twenty minutes. Each failover drops connections for 20-40 seconds, which is surfacing "
                + "to customers as intermittent 500s on file listing.",
            Severity.CRITICAL,
            IncidentStatus.INVESTIGATING,
            "CLOUD",
            "daniel.okonkwo@example.com",
            CreatedMinutesAgo: 27,
            AcknowledgedMinutesAgo: 22,
            AcknowledgedByEmail: "evelyn.shaw@example.com",
            ResolvedMinutesAgo: null,
            EscalatedMinutesAgo: 19,
            CommanderEmail: "evelyn.shaw@example.com",
            ParticipantEmails:
            [
                "daniel.okonkwo@example.com",
                "evelyn.shaw@example.com",
                "priya.raghavan@example.com",
                "kenji.mori@example.com",
                "olivia.brennan@example.com",
                "catherine.lemaire@example.com",
            ],
            Tasks:
            [
                new("Pin the instance to a single zone to stop the flapping", IncidentTaskStatus.DONE,
                    "evelyn.shaw@example.com"),
                new("Pull the failover logs for all four events", IncidentTaskStatus.DONE,
                    "daniel.okonkwo@example.com"),
                new("Check disk saturation on the standby replica", IncidentTaskStatus.IN_PROGRESS,
                    "priya.raghavan@example.com"),
                new("Rebuild the standby from a fresh snapshot", IncidentTaskStatus.IN_PROGRESS,
                    "kenji.mori@example.com"),
                new("Write up the customer-facing summary for the status page", IncidentTaskStatus.TODO,
                    "olivia.brennan@example.com"),
            ],
            Comments:
            [
                new("daniel.okonkwo@example.com",
                    "Fourth failover in twenty minutes. Connections drop for 20-40s each time. Opening "
                        + "this as CRITICAL.", 27),
                new("evelyn.shaw@example.com",
                    "Taking this one. Pinning the instance to us-east1-b now so it stops bouncing while "
                        + "we work out why.", 22),
                new("priya.raghavan@example.com",
                    "Standby replica disk is at 94%. That would explain the health check failing and "
                        + "triggering the failover.", 15),
                new("kenji.mori@example.com",
                    "Agreed, that is almost certainly it. Rebuilding the standby from a snapshot rather "
                        + "than trying to reclaim space in place.", 11),
                new("evelyn.shaw@example.com",
                    "Pinning held - no further failovers in the last 10 minutes. Keeping this open until "
                        + "the standby is back and healthy.", 6),
                new("olivia.brennan@example.com",
                    "Drafting the status page note now. Will post it once the rebuild finishes.", 3),
            ],
            Activity:
            [
                new("daniel.okonkwo@example.com", "created the incident", 27),
                new("evelyn.shaw@example.com", "acknowledged the incident", 22),
                new("evelyn.shaw@example.com", "was assigned as Incident Commander", 21),
                new("evelyn.shaw@example.com", "escalated the incident to Google Cloud leadership", 19),
                new("evelyn.shaw@example.com", "changed status: OPEN -> INVESTIGATING", 18),
                new("priya.raghavan@example.com",
                    "changed task status: Check disk saturation on the standby replica -> IN_PROGRESS", 15),
                new("kenji.mori@example.com",
                    "changed task status: Rebuild the standby from a fresh snapshot -> IN_PROGRESS", 11),
                new("evelyn.shaw@example.com",
                    "changed task status: Pin the instance to a single zone to stop the flapping -> DONE", 8),
            ]
        ),

        // ---- 5. Mid-flight, a couple of hours in.
        new(
            "Live chat messages delayed by up to 40 seconds",
            "Messages posted in live chat are taking 20-40 seconds to appear for viewers. Playback "
                + "itself is fine. Worst on streams above roughly 50k concurrent viewers.",
            Severity.HIGH,
            IncidentStatus.INVESTIGATING,
            "YOUTUBE",
            "tiana.brooks@example.com",
            CreatedMinutesAgo: 96,
            AcknowledgedMinutesAgo: 89,
            AcknowledgedByEmail: "luis.fernandez@example.com",
            ResolvedMinutesAgo: null,
            EscalatedMinutesAgo: null,
            CommanderEmail: "noah.blackwood@example.com",
            ParticipantEmails:
            [
                "tiana.brooks@example.com",
                "luis.fernandez@example.com",
                "noah.blackwood@example.com",
                "hannah.kim@example.com",
            ],
            Tasks:
            [
                new("Confirm the fan-out queue backlog in the chat service", IncidentTaskStatus.DONE,
                    "luis.fernandez@example.com"),
                new("Scale the chat fan-out workers to 3x", IncidentTaskStatus.DONE,
                    "noah.blackwood@example.com"),
                new("Verify delivery latency on the three largest live streams", IncidentTaskStatus.IN_PROGRESS,
                    "tiana.brooks@example.com"),
                new("Notify the creators affected during the window", IncidentTaskStatus.TODO,
                    "hannah.kim@example.com"),
            ],
            Comments:
            [
                new("tiana.brooks@example.com",
                    "Backlog on the fan-out queue is sitting at about 2.1 million messages and climbing.", 94),
                new("noah.blackwood@example.com",
                    "Scaled the workers to 3x. Backlog is draining - down to 600k already.", 54),
                new("tiana.brooks@example.com",
                    "Delivery latency on the big three streams is back under 2 seconds. Watching for "
                        + "another 30 minutes before I call it.", 12),
            ],
            Activity:
            [
                new("tiana.brooks@example.com", "created the incident", 96),
                new("luis.fernandez@example.com", "acknowledged the incident", 89),
                new("noah.blackwood@example.com", "was assigned as Incident Commander", 86),
                new("noah.blackwood@example.com", "changed status: OPEN -> INVESTIGATING", 85),
                new("noah.blackwood@example.com",
                    "changed task status: Scale the chat fan-out workers to 3x -> DONE", 52),
            ]
        ),

        // ---- 6. A slower-burning MEDIUM, most of a working day old.
        new(
            "Play Store install failures on Pixel 9 after the 14.2 rollout",
            "Installs and updates fail at about 30% on Pixel 9 devices that took the 14.2 system update. "
                + "Retrying usually works on the second attempt, so the reports came in slowly.",
            Severity.MEDIUM,
            IncidentStatus.INVESTIGATING,
            "PLATFORMS",
            "haruto.sato@example.com",
            CreatedMinutesAgo: 284,
            AcknowledgedMinutesAgo: 243,
            AcknowledgedByEmail: "derek.lawson@example.com",
            ResolvedMinutesAgo: null,
            EscalatedMinutesAgo: null,
            CommanderEmail: "derek.lawson@example.com",
            ParticipantEmails:
            [
                "haruto.sato@example.com",
                "kwame.asante@example.com",
                "derek.lawson@example.com",
            ],
            Tasks:
            [
                new("Reproduce on a 14.2 device with a clean profile", IncidentTaskStatus.DONE,
                    "haruto.sato@example.com"),
                new("Trace the install verifier against the new signing flow", IncidentTaskStatus.IN_PROGRESS,
                    "kwame.asante@example.com"),
                new("Decide whether to hold the remaining rollout", IncidentTaskStatus.TODO,
                    "derek.lawson@example.com"),
            ],
            Comments:
            [
                new("haruto.sato@example.com",
                    "Reproduced on a clean 14.2 device. Fails the first time, succeeds on retry, which "
                        + "matches every report we have.", 240),
                new("kwame.asante@example.com",
                    "Install verifier is timing out against the new signing service on cold start. "
                        + "Tracing it now.", 95),
            ],
            Activity:
            [
                new("haruto.sato@example.com", "created the incident", 284),
                new("derek.lawson@example.com", "acknowledged the incident", 243),
                new("derek.lawson@example.com", "changed status: OPEN -> INVESTIGATING", 240),
            ]
        ),

        // ---- 7. Closed yesterday. Every task done, so the Tasks panel shows
        // a full 4/4 count and a column of struck-through titles.
        new(
            "Shared build cache corruption turning CI red across repos",
            "A poisoned entry in the shared build cache made roughly 400 CI jobs fail with linker errors "
                + "that had nothing to do with the code being tested. Fixed by evicting the bad entries "
                + "and adding a checksum check on write.",
            Severity.HIGH,
            IncidentStatus.RESOLVED,
            "CORE",
            "nora.lindqvist@example.com",
            CreatedMinutesAgo: 1510,
            AcknowledgedMinutesAgo: 1478,
            AcknowledgedByEmail: "abigail.turner@example.com",
            ResolvedMinutesAgo: 1182,
            EscalatedMinutesAgo: null,
            CommanderEmail: "abigail.turner@example.com",
            ParticipantEmails:
            [
                "nora.lindqvist@example.com",
                "abigail.turner@example.com",
                "hiroshi.tanaka@example.com",
                "sophie.marchand@example.com",
            ],
            Tasks:
            [
                new("Identify which cache keys are poisoned", IncidentTaskStatus.DONE,
                    "hiroshi.tanaka@example.com"),
                new("Evict the bad entries and unblock the queue", IncidentTaskStatus.DONE,
                    "abigail.turner@example.com"),
                new("Add a checksum check on cache write", IncidentTaskStatus.DONE,
                    "nora.lindqvist@example.com"),
                new("Re-run the failed jobs and confirm green", IncidentTaskStatus.DONE,
                    "sophie.marchand@example.com"),
            ],
            Comments:
            [
                new("nora.lindqvist@example.com",
                    "Linker errors on code nobody touched. Nine different repos, all green yesterday.", 1508),
                new("hiroshi.tanaka@example.com",
                    "Found it - 14 poisoned keys, all written during yesterday's partial disk failure on "
                        + "cache node 3.", 1340),
                new("abigail.turner@example.com",
                    "Evicted, queue is draining, and the checksum check is merged so this cannot happen "
                        + "the same way twice. Closing.", 1182),
            ],
            Activity:
            [
                new("nora.lindqvist@example.com", "created the incident", 1510),
                new("abigail.turner@example.com", "acknowledged the incident", 1478),
                new("abigail.turner@example.com", "changed status: OPEN -> INVESTIGATING", 1470),
                new("abigail.turner@example.com", "changed status: INVESTIGATING -> RESOLVED", 1182),
            ]
        ),

        // ---- 8. Closed two days ago. Kept in the board so the RESOLVED
        // filter and the stat tiles have more than one row to show.
        new(
            "Workspace SSO login loop for three enterprise tenants",
            "Users at three large tenants were bounced between the identity provider and the Workspace "
                + "sign-in page indefinitely. Caused by a clock skew of 6 minutes on one auth node, which "
                + "invalidated every assertion it saw.",
            Severity.CRITICAL,
            IncidentStatus.RESOLVED,
            "CLOUD",
            "victor.chang@example.com",
            CreatedMinutesAgo: 2890,
            AcknowledgedMinutesAgo: 2881,
            AcknowledgedByEmail: "olivia.brennan@example.com",
            ResolvedMinutesAgo: 2602,
            EscalatedMinutesAgo: 2875,
            CommanderEmail: "olivia.brennan@example.com",
            ParticipantEmails:
            [
                "victor.chang@example.com",
                "olivia.brennan@example.com",
                "marcus.webb@example.com",
            ],
            Tasks:
            [
                new("Pull the rejected assertions and find what they share", IncidentTaskStatus.DONE,
                    "victor.chang@example.com"),
                new("Take the skewed auth node out of rotation", IncidentTaskStatus.DONE,
                    "marcus.webb@example.com"),
                new("Add a clock skew alert across the auth fleet", IncidentTaskStatus.DONE,
                    "victor.chang@example.com"),
            ],
            Comments:
            [
                new("victor.chang@example.com",
                    "Every rejected assertion came back from the same auth node. Its clock is six minutes "
                        + "ahead, so it treats valid assertions as issued in the future.", 2800),
                new("olivia.brennan@example.com",
                    "Node is out of rotation and all three tenants confirm they can sign in. Resolving, "
                        + "with the skew alert tracked as follow-up work.", 2602),
            ],
            Activity:
            [
                new("victor.chang@example.com", "created the incident", 2890),
                new("olivia.brennan@example.com", "acknowledged the incident", 2881),
                new("olivia.brennan@example.com", "escalated the incident to Google Cloud leadership", 2875),
                new("olivia.brennan@example.com", "changed status: INVESTIGATING -> RESOLVED", 2602),
            ]
        ),
        // ---- 9. A CRITICAL that is only four minutes old, so its clock is
        // still counting (CRITICAL gets 15 minutes). Deliberately has no
        // commander yet - the page shows "Nobody yet", which is what the
        // first minutes of a real incident actually look like.
        new(
            "Inference fleet OOM-killing serving pods for the Gemini API",
            "Serving pods in the europe-west4 inference fleet are being OOM-killed within 90 seconds of "
                + "starting. About a third of the fleet is in a crash loop and the rest is absorbing the "
                + "traffic, so latency is climbing fast.",
            Severity.CRITICAL,
            IncidentStatus.OPEN,
            "DEEPMIND",
            "chiara.bianchi@example.com",
            CreatedMinutesAgo: 4,
            AcknowledgedMinutesAgo: null,
            AcknowledgedByEmail: null,
            ResolvedMinutesAgo: null,
            EscalatedMinutesAgo: null,
            CommanderEmail: null,
            ParticipantEmails:
            [
                "chiara.bianchi@example.com",
                "pavel.novak@example.com",
                "ingrid.weber@example.com",
                "yusuf.demir@example.com",
                "priya.raghavan@example.com",
                "evelyn.shaw@example.com",
            ],
            Tasks:
            [
                new("Capture a heap profile from a pod before it is killed", IncidentTaskStatus.IN_PROGRESS,
                    "pavel.novak@example.com"),
                new("Roll back to the previous serving image", IncidentTaskStatus.TODO,
                    "chiara.bianchi@example.com"),
                new("Shift europe-west4 traffic to us-central1", IncidentTaskStatus.TODO,
                    "priya.raghavan@example.com"),
                new("Check whether the new tokenizer raised per-request memory", IncidentTaskStatus.TODO,
                    "ingrid.weber@example.com"),
            ],
            Comments:
            [
                new("chiara.bianchi@example.com",
                    "A third of the europe-west4 fleet is crash-looping. Memory limit is 16GB and pods are "
                        + "hitting it almost immediately.", 4),
                new("pavel.novak@example.com",
                    "The serving image went out 25 minutes ago. Timing lines up exactly.", 2),
            ],
            Activity:
            [
                new("chiara.bianchi@example.com", "created the incident", 4),
                new("pavel.novak@example.com", "joined the incident", 3),
                new("pavel.novak@example.com",
                    "changed task status: Capture a heap profile from a pod before it is killed -> IN_PROGRESS", 2),
            ]
        ),

        // ---- 10. The widest one: seven people from four different
        // departments, because a payments problem is never only one team's.
        // Also HIGH and overdue, so it carries a breach badge alongside the
        // CRITICAL one at the top of the board.
        new(
            "Payments reconciliation feed stalled for APAC merchants",
            "The nightly reconciliation feed has not produced a file for 14 hours. Merchant payouts in "
                + "APAC are on hold until it does, and support is taking calls from the three largest "
                + "accounts in the region.",
            Severity.HIGH,
            IncidentStatus.OPEN,
            "GBO",
            "sandra.yeboah@example.com",
            CreatedMinutesAgo: 84,
            AcknowledgedMinutesAgo: null,
            AcknowledgedByEmail: null,
            ResolvedMinutesAgo: null,
            EscalatedMinutesAgo: 40,
            CommanderEmail: "henrik.dahl@example.com",
            ParticipantEmails:
            [
                "sandra.yeboah@example.com",
                "henrik.dahl@example.com",
                "thomas.reinhardt@example.com",
                "keiko.yamamoto@example.com",
                "robert.kinsley@example.com",
                "marcus.webb@example.com",
                "felix.brandt@example.com",
            ],
            Tasks:
            [
                new("Confirm how many merchants are waiting on a payout", IncidentTaskStatus.DONE,
                    "thomas.reinhardt@example.com"),
                new("Find where the feed job is stuck", IncidentTaskStatus.IN_PROGRESS,
                    "marcus.webb@example.com"),
                new("Reconcile yesterday by hand for the top three accounts", IncidentTaskStatus.IN_PROGRESS,
                    "keiko.yamamoto@example.com"),
                new("Agree a holding message for merchant support", IncidentTaskStatus.TODO,
                    "sandra.yeboah@example.com"),
                new("Decide whether payouts are released before reconciliation", IncidentTaskStatus.TODO,
                    "robert.kinsley@example.com"),
            ],
            Comments:
            [
                new("sandra.yeboah@example.com",
                    "No file since 02:00. Support has had calls from the three biggest APAC accounts "
                        + "already this morning.", 82),
                new("marcus.webb@example.com",
                    "The job is alive but sitting on a lock that was never released. Looks like it died "
                        + "mid-transaction during the maintenance window.", 55),
                new("robert.kinsley@example.com",
                    "Finance will not release payouts against unreconciled totals. Keiko is doing the top "
                        + "three by hand so the largest merchants are not held up.", 38),
                new("henrik.dahl@example.com",
                    "Taking commander on this. Nobody acknowledged it for over an hour, which is the part "
                        + "we need to fix in the review afterwards.", 36),
            ],
            Activity:
            [
                new("sandra.yeboah@example.com", "created the incident", 84),
                new("marcus.webb@example.com", "joined the incident", 58),
                new("keiko.yamamoto@example.com", "joined the incident", 50),
                new("henrik.dahl@example.com", "escalated the incident to Global Business Organization leadership", 40),
                new("henrik.dahl@example.com", "was assigned as Incident Commander", 36),
                new("marcus.webb@example.com",
                    "changed task status: Find where the feed job is stuck -> IN_PROGRESS", 54),
            ]
        ),

        // ---- 11. MEDIUM and open, comfortably inside its four-hour budget.
        // A finance problem rather than an engineering one, to show the board
        // is not only for outages.
        new(
            "Quarter-end revenue recognition job failed overnight",
            "The revenue recognition batch failed partway through and left roughly 9,000 journal entries "
                + "unposted. Nothing is lost, but the close calendar has no slack in it and the numbers "
                + "are wrong until it reruns.",
            Severity.MEDIUM,
            IncidentStatus.OPEN,
            "FINANCE",
            "jonathan.pierce@example.com",
            CreatedMinutesAgo: 152,
            AcknowledgedMinutesAgo: null,
            AcknowledgedByEmail: null,
            ResolvedMinutesAgo: null,
            EscalatedMinutesAgo: null,
            CommanderEmail: null,
            ParticipantEmails:
            [
                "jonathan.pierce@example.com",
                "keiko.yamamoto@example.com",
                "nora.lindqvist@example.com",
            ],
            Tasks:
            [
                new("Work out exactly which entries were left unposted", IncidentTaskStatus.DONE,
                    "jonathan.pierce@example.com"),
                new("Rerun the batch from the last clean checkpoint", IncidentTaskStatus.IN_PROGRESS,
                    "nora.lindqvist@example.com"),
                new("Re-check the close calendar against the new finish time", IncidentTaskStatus.TODO,
                    "keiko.yamamoto@example.com"),
            ],
            Comments:
            [
                new("jonathan.pierce@example.com",
                    "9,042 entries unposted. The job died on a timeout, not on bad data, so a rerun should "
                        + "be clean.", 150),
                new("nora.lindqvist@example.com",
                    "Rerunning from the 01:40 checkpoint. It took about two hours last quarter.", 66),
            ],
            Activity:
            [
                new("jonathan.pierce@example.com", "created the incident", 152),
                new("nora.lindqvist@example.com", "joined the incident", 70),
                new("nora.lindqvist@example.com",
                    "changed task status: Rerun the batch from the last clean checkpoint -> IN_PROGRESS", 66),
            ]
        ),

        // ---- 12. LOW and being worked on - the quietest combination the
        // board can show, and a reminder that privacy and legal work runs
        // through the same process as an outage.
        new(
            "Data subject export tool returning truncated archives",
            "Three data subject access requests came back with archives missing the activity history "
                + "section. The requests are answerable within the statutory window, but not with files "
                + "that are quietly incomplete.",
            Severity.LOW,
            IncidentStatus.INVESTIGATING,
            "LEGAL",
            "ahmed.farouk@example.com",
            CreatedMinutesAgo: 420,
            AcknowledgedMinutesAgo: 395,
            AcknowledgedByEmail: "diane.kowalczyk@example.com",
            ResolvedMinutesAgo: null,
            EscalatedMinutesAgo: null,
            CommanderEmail: "diane.kowalczyk@example.com",
            ParticipantEmails:
            [
                "ahmed.farouk@example.com",
                "diane.kowalczyk@example.com",
                "margaret.whitfield@example.com",
                "victor.chang@example.com",
            ],
            Tasks:
            [
                new("Reproduce the truncation on a test account", IncidentTaskStatus.DONE,
                    "victor.chang@example.com"),
                new("Confirm how many requests since January are affected", IncidentTaskStatus.IN_PROGRESS,
                    "ahmed.farouk@example.com"),
                new("Decide whether the three requesters need a corrected export", IncidentTaskStatus.TODO,
                    "margaret.whitfield@example.com"),
            ],
            Comments:
            [
                new("ahmed.farouk@example.com",
                    "Three archives all missing the same section. Too consistent to be a one-off.", 418),
                new("victor.chang@example.com",
                    "Reproduced it. The export times out collecting activity history for accounts with more "
                        + "than about 50,000 events, and writes the archive anyway instead of failing.", 300),
                new("diane.kowalczyk@example.com",
                    "Then we reissue all three, and we check every export since January before anyone asks "
                        + "us to.", 280),
            ],
            Activity:
            [
                new("ahmed.farouk@example.com", "created the incident", 420),
                new("diane.kowalczyk@example.com", "acknowledged the incident", 395),
                new("diane.kowalczyk@example.com", "was assigned as Incident Commander", 392),
                new("diane.kowalczyk@example.com", "changed status: OPEN -> INVESTIGATING", 390),
            ]
        ),

        // ---- 13. MEDIUM, closed earlier today.
        new(
            "Campaign landing pages serving stale pricing after CMS publish",
            "Six campaign landing pages kept serving last quarter's pricing for about two hours after the "
                + "new pricing went live, because the CDN was not purged as part of the publish step.",
            Severity.MEDIUM,
            IncidentStatus.RESOLVED,
            "MARKETING",
            "emma.lindgren@example.com",
            CreatedMinutesAgo: 610,
            AcknowledgedMinutesAgo: 598,
            AcknowledgedByEmail: "lucia.moretti@example.com",
            ResolvedMinutesAgo: 470,
            EscalatedMinutesAgo: null,
            CommanderEmail: "lucia.moretti@example.com",
            ParticipantEmails:
            [
                "emma.lindgren@example.com",
                "lucia.moretti@example.com",
                "hugo.martins@example.com",
                "sofia.castellanos@example.com",
            ],
            Tasks:
            [
                new("List every page still showing old pricing", IncidentTaskStatus.DONE,
                    "hugo.martins@example.com"),
                new("Purge the CDN for the affected paths", IncidentTaskStatus.DONE,
                    "emma.lindgren@example.com"),
                new("Add a purge step to the publish checklist", IncidentTaskStatus.DONE,
                    "sofia.castellanos@example.com"),
            ],
            Comments:
            [
                new("hugo.martins@example.com",
                    "Six pages, all on the campaign subdomain. Everything on the main site picked the new "
                        + "pricing up immediately.", 605),
                new("lucia.moretti@example.com",
                    "Purged and verified from three regions. Adding the purge to the checklist so publish "
                        + "cannot silently skip it again.", 470),
            ],
            Activity:
            [
                new("emma.lindgren@example.com", "created the incident", 610),
                new("lucia.moretti@example.com", "acknowledged the incident", 598),
                new("lucia.moretti@example.com", "changed status: OPEN -> INVESTIGATING", 596),
                new("lucia.moretti@example.com", "changed status: INVESTIGATING -> RESOLVED", 470),
            ]
        ),

        // ---- 14. LOW, closed yesterday. Five people, and the two facilities
        // contractors here also appear on the campus incidents above - which
        // is the point: the same people turn up across incidents, the way
        // they do in a real company.
        new(
            "New-hire badge provisioning backlog before Monday orientation",
            "Forty-one new starters had no badge provisioned with orientation due Monday morning. The "
                + "provisioning queue had been silently failing since the identity system upgrade on "
                + "Thursday.",
            Severity.LOW,
            IncidentStatus.RESOLVED,
            "PEOPLEOPS",
            "carmen.ortiz@example.com",
            CreatedMinutesAgo: 1760,
            AcknowledgedMinutesAgo: 1735,
            AcknowledgedByEmail: "amara.nwachukwu@example.com",
            ResolvedMinutesAgo: 1402,
            EscalatedMinutesAgo: null,
            CommanderEmail: "amara.nwachukwu@example.com",
            ParticipantEmails:
            [
                "carmen.ortiz@example.com",
                "amara.nwachukwu@example.com",
                "ana.moreira@example.com",
                "ibrahim.keita@example.com",
                "dev.patel@example.com",
            ],
            Tasks:
            [
                new("Get the list of starters with no badge", IncidentTaskStatus.DONE,
                    "carmen.ortiz@example.com"),
                new("Drain the stuck provisioning queue", IncidentTaskStatus.DONE,
                    "dev.patel@example.com"),
                new("Print and encode the backlog of badges", IncidentTaskStatus.DONE,
                    "ibrahim.keita@example.com"),
                new("Add an alert for a provisioning queue that stops moving", IncidentTaskStatus.DONE,
                    "ana.moreira@example.com"),
            ],
            Comments:
            [
                new("carmen.ortiz@example.com",
                    "Forty-one starters, orientation is Monday at 09:00. They cannot get into the building "
                        + "without badges.", 1758),
                new("dev.patel@example.com",
                    "Queue was stuck behind one request that kept retrying since Thursday's upgrade. "
                        + "Cleared it and the rest went through in about ten minutes.", 1500),
                new("amara.nwachukwu@example.com",
                    "All 41 badges printed and ready at reception. Closing - the alert Ana added is what "
                        + "stops this being a surprise next time.", 1402),
            ],
            Activity:
            [
                new("carmen.ortiz@example.com", "created the incident", 1760),
                new("amara.nwachukwu@example.com", "acknowledged the incident", 1735),
                new("amara.nwachukwu@example.com", "changed status: OPEN -> INVESTIGATING", 1730),
                new("amara.nwachukwu@example.com", "changed status: INVESTIGATING -> RESOLVED", 1402),
            ]
        ),

        // ---- 15. The last department on the board, and a nice illustration
        // of why facilities and infrastructure end up on the same incident:
        // the room getting hot is a workplace problem, the machines in it
        // are not.
        new(
            "HVAC failure raising ambient temperature in the Building 9 server room",
            "Cooling in the Building 9 server room failed at about 06:40. Ambient is at 31C and rising "
                + "roughly a degree every twenty minutes. Thermal shutdown for the racks in there starts "
                + "at 38C.",
            Severity.MEDIUM,
            IncidentStatus.INVESTIGATING,
            "REWS",
            "ana.moreira@example.com",
            CreatedMinutesAgo: 68,
            AcknowledgedMinutesAgo: 61,
            AcknowledgedByEmail: "grace.okafor@example.com",
            ResolvedMinutesAgo: null,
            EscalatedMinutesAgo: 55,
            CommanderEmail: "grace.okafor@example.com",
            ParticipantEmails:
            [
                "ana.moreira@example.com",
                "grace.okafor@example.com",
                "ibrahim.keita@example.com",
                "miguel.ferreira@example.com",
                "mateo.herrera@example.com",
            ],
            Tasks:
            [
                new("Get portable cooling units into the room", IncidentTaskStatus.DONE,
                    "ibrahim.keita@example.com"),
                new("Call out the HVAC contractor", IncidentTaskStatus.DONE,
                    "miguel.ferreira@example.com"),
                new("Shed non-essential load on the racks in Building 9", IncidentTaskStatus.IN_PROGRESS,
                    "mateo.herrera@example.com"),
                new("Plan a failover if ambient reaches 36C", IncidentTaskStatus.TODO,
                    "grace.okafor@example.com"),
            ],
            Comments:
            [
                new("ana.moreira@example.com",
                    "Cooling dropped out at 06:40. Ambient 31C and climbing about a degree every twenty "
                        + "minutes.", 66),
                new("mateo.herrera@example.com",
                    "Shedding what I can onto other sites. That buys time, it does not fix the room.", 42),
                new("grace.okafor@example.com",
                    "Contractor is 40 minutes out. Portable units are in and the climb has slowed to about "
                        + "half a degree. We plan the failover anyway rather than find out at 36C.", 20),
            ],
            Activity:
            [
                new("ana.moreira@example.com", "created the incident", 68),
                new("grace.okafor@example.com", "acknowledged the incident", 61),
                new("grace.okafor@example.com", "escalated the incident to Real Estate & Workplace Services leadership", 55),
                new("grace.okafor@example.com", "changed status: OPEN -> INVESTIGATING", 54),
                new("ibrahim.keita@example.com",
                    "changed task status: Get portable cooling units into the room -> DONE", 30),
                new("mateo.herrera@example.com",
                    "changed task status: Shed non-essential load on the racks in Building 9 -> IN_PROGRESS", 42),
            ]
        ),
        // ---- 16. A security incident rather than an outage. Nothing is
        // down, which is exactly why this one is worth showing: the same
        // process handles "a key got out" as handles "the database fell
        // over", and it pulls Legal in alongside the engineers.
        new(
            "Service account key for the billing exporter leaked in a public repo",
            "A long-lived service account key with read access to the billing export bucket was committed "
                + "to a public GitHub repository eleven days ago. The key is valid and nothing is down - "
                + "the question is what it was used for before we found it.",
            Severity.CRITICAL,
            IncidentStatus.INVESTIGATING,
            "CORE",
            "victor.chang@example.com",
            CreatedMinutesAgo: 47,
            AcknowledgedMinutesAgo: 44,
            AcknowledgedByEmail: "charles.nwosu@example.com",
            ResolvedMinutesAgo: null,
            EscalatedMinutesAgo: 42,
            CommanderEmail: "charles.nwosu@example.com",
            ParticipantEmails:
            [
                "victor.chang@example.com",
                "charles.nwosu@example.com",
                "sophie.marchand@example.com",
                "marcus.webb@example.com",
                "diane.kowalczyk@example.com",
                "ahmed.farouk@example.com",
            ],
            Tasks:
            [
                new("Revoke the key and rotate the service account", IncidentTaskStatus.DONE,
                    "victor.chang@example.com"),
                new("Pull 11 days of access logs for that account", IncidentTaskStatus.IN_PROGRESS,
                    "marcus.webb@example.com"),
                new("Work out whether any customer data was read", IncidentTaskStatus.IN_PROGRESS,
                    "sophie.marchand@example.com"),
                new("Assess whether this is notifiable, and to whom", IncidentTaskStatus.TODO,
                    "ahmed.farouk@example.com"),
                new("Scan every public repo for other committed credentials", IncidentTaskStatus.TODO,
                    "victor.chang@example.com"),
            ],
            Comments:
            [
                new("victor.chang@example.com",
                    "Key is revoked as of three minutes ago. It was live for eleven days, so the real work "
                        + "is the access log review, not the rotation.", 44),
                new("charles.nwosu@example.com",
                    "Taking commander. Treating this as a possible data incident until the logs say "
                        + "otherwise, not the other way round.", 42),
                new("marcus.webb@example.com",
                    "Eleven days of logs pulled. First pass shows no reads from outside our own CI ranges, "
                        + "but I want a second pair of eyes before anyone relies on that.", 22),
                new("diane.kowalczyk@example.com",
                    "Noted. Nothing goes to a regulator or a customer until we have the log review in "
                        + "writing - and if it turns out data was read, it goes out the same day.", 14),
            ],
            Activity:
            [
                new("victor.chang@example.com", "created the incident", 47),
                new("charles.nwosu@example.com", "acknowledged the incident", 44),
                new("charles.nwosu@example.com", "escalated the incident to Core Systems & Experiences leadership", 42),
                new("charles.nwosu@example.com", "was assigned as Incident Commander", 41),
                new("charles.nwosu@example.com", "changed status: OPEN -> INVESTIGATING", 40),
                new("victor.chang@example.com",
                    "changed task status: Revoke the key and rotate the service account -> DONE", 44),
                new("marcus.webb@example.com",
                    "changed task status: Pull 11 days of access logs for that account -> IN_PROGRESS", 38),
            ]
        ),

        // ---- 17. Abuse rather than failure: everything is working exactly
        // as built, and that is the problem. Includes the content moderation
        // contractor, because the people who see this first are usually not
        // the engineers.
        new(
            "Coordinated spam uploads slipping past the moderation classifier",
            "About 4,000 near-identical videos have been uploaded from roughly 600 new accounts in the "
                + "last two hours, all pointing at the same off-platform payment page. The classifier "
                + "scores them as clean because each one is just different enough.",
            Severity.HIGH,
            IncidentStatus.OPEN,
            "YOUTUBE",
            "andre.kowalski@example.com",
            CreatedMinutesAgo: 31,
            AcknowledgedMinutesAgo: null,
            AcknowledgedByEmail: null,
            ResolvedMinutesAgo: null,
            EscalatedMinutesAgo: null,
            CommanderEmail: null,
            ParticipantEmails:
            [
                "andre.kowalski@example.com",
                "adaeze.okoro@example.com",
                "noah.blackwood@example.com",
                "yuki.nakamura@example.com",
                "rebecca.stern@example.com",
            ],
            Tasks:
            [
                new("Pull the full list of accounts in the cluster", IncidentTaskStatus.DONE,
                    "yuki.nakamura@example.com"),
                new("Rate-limit new-account uploads from the source ranges", IncidentTaskStatus.IN_PROGRESS,
                    "noah.blackwood@example.com"),
                new("Get the payment page added to the blocklist", IncidentTaskStatus.TODO,
                    "rebecca.stern@example.com"),
                new("Queue the cluster for human review before any takedown", IncidentTaskStatus.TODO,
                    "andre.kowalski@example.com"),
            ],
            Comments:
            [
                new("andre.kowalski@example.com",
                    "Moderation queue is full of the same video with the intro trimmed by a second or two "
                        + "each time. Six hundred accounts, all created this week.", 30),
                new("yuki.nakamura@example.com",
                    "They are clustered on three ASNs and the upload timing is on a fixed interval. This "
                        + "is scripted, not a trend.", 18),
                new("adaeze.okoro@example.com",
                    "Rate-limit first, takedowns after human review. I would rather be an hour slower than "
                        + "remove four thousand videos on a classifier we already know is wrong here.", 9),
            ],
            Activity:
            [
                new("andre.kowalski@example.com", "created the incident", 31),
                new("yuki.nakamura@example.com", "joined the incident", 20),
                new("adaeze.okoro@example.com", "joined the incident", 11),
                new("yuki.nakamura@example.com",
                    "changed task status: Pull the full list of accounts in the cluster -> DONE", 16),
                new("noah.blackwood@example.com",
                    "changed task status: Rate-limit new-account uploads from the source ranges -> IN_PROGRESS", 8),
            ]
        ),

        // ---- 18. Nothing technical at all. Somebody could be sent to
        // hospital by this one, which is a useful reminder that severity is
        // about consequences and not about how much engineering is involved.
        new(
            "Allergen labelling wrong on the Building 7 cafe hot counter",
            "The hot counter in Building 7 ran a dish containing sesame under a label that did not list "
                + "it, for roughly ninety minutes of the lunch service. Around 300 people were served "
                + "from that counter in the window.",
            Severity.HIGH,
            IncidentStatus.INVESTIGATING,
            "CAMPUS",
            "giulia.ferraro@example.com",
            CreatedMinutesAgo: 58,
            AcknowledgedMinutesAgo: 55,
            AcknowledgedByEmail: "miguel.ferreira@example.com",
            ResolvedMinutesAgo: null,
            EscalatedMinutesAgo: 52,
            CommanderEmail: "miguel.ferreira@example.com",
            ParticipantEmails:
            [
                "giulia.ferraro@example.com",
                "miguel.ferreira@example.com",
                "nadia.rahman@example.com",
                "amara.nwachukwu@example.com",
                "grace.okafor@example.com",
            ],
            Tasks:
            [
                new("Close the counter and pull the remaining dish", IncidentTaskStatus.DONE,
                    "giulia.ferraro@example.com"),
                new("Get a notice up at every entrance to the cafe", IncidentTaskStatus.DONE,
                    "grace.okafor@example.com"),
                new("Send a campus-wide notice naming the dish and the window", IncidentTaskStatus.IN_PROGRESS,
                    "amara.nwachukwu@example.com"),
                new("Have the on-site clinic standing by for the rest of the day", IncidentTaskStatus.DONE,
                    "nadia.rahman@example.com"),
                new("Audit every label against the supplier spec before tomorrow", IncidentTaskStatus.TODO,
                    "giulia.ferraro@example.com"),
            ],
            Comments:
            [
                new("giulia.ferraro@example.com",
                    "Supplier changed the recipe and the spec sheet, we printed from the old one. Counter "
                        + "is closed and the dish is pulled.", 56),
                new("nadia.rahman@example.com",
                    "Clinic is staffed and has epinephrine on hand. No reactions reported so far, but the "
                        + "window only closed twenty minutes ago.", 40),
                new("amara.nwachukwu@example.com",
                    "Campus-wide notice going out now - dish name, counter, and the exact time window, so "
                        + "people can work out whether it affects them rather than guessing.", 12),
            ],
            Activity:
            [
                new("giulia.ferraro@example.com", "created the incident", 58),
                new("miguel.ferreira@example.com", "acknowledged the incident", 55),
                new("miguel.ferreira@example.com", "escalated the incident to Campus Operations & Hospitality leadership", 52),
                new("miguel.ferreira@example.com", "was assigned as Incident Commander", 51),
                new("miguel.ferreira@example.com", "changed status: OPEN -> INVESTIGATING", 50),
                new("giulia.ferraro@example.com",
                    "changed task status: Close the counter and pull the remaining dish -> DONE", 54),
                new("nadia.rahman@example.com",
                    "changed task status: Have the on-site clinic standing by for the rest of the day -> DONE", 38),
            ]
        ),
    ];
}
