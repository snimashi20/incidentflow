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
    ];
}
