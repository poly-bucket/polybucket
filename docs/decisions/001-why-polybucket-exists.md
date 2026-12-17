# ADR-001: Polybucket exists so a 3D model library can outlive any one website

## Status

Accepted

## Date

2026-12-17

Work toward this decision started in 2020. This record is the first written form of it. Polybucket 1.0 (12 December 2026) is the first public baseline that matches it.

## Context

In 2020 I set out to build a self-hosted website for 3D models.

The spark to create this happened when a model (I had previously found and printed) was taken down. I had told a friend I would print it. The creator had removed it from Thingiverse. Months later the same model appeared on Cults3D, behind a paywall. I eventually bought it, anyways. The creator spent real time on that design. They may take it down, and they may charge for it. That authority stays with them. What failed was my ability to keep a file after it's designer changed their mind (and they reserve the right to do so).

The next issue was mass-model storage on a typical filesystem. After years of being in the hobby, my collection gigabytes of meshes became cumbersome to manage. Windows, Linux, and macOS store the bytes. They do not catalog meshes, licenses, remixes, or previews. A folder scheme that makes sense to one person fails as soon as someone else has to use it. That other person may also refuse to keep the archive. A shared library needs search, a preview, a license, and a clear choice between public, unlisted, and private. A directory tree has none of those.

The hosted catalog was a poor daily tool at the time. Thingiverse was the default, the role MakerWorld fills now. I hit the same bugs often: infinite scroll repeated models I had already seen, paged results still showed duplicates after I turned infinite scroll off, and thumbnails failed on a good connection. I used to describe those bugs with contempt. Building this application changed that. I understand how those defects reach production. The empathy raised the standard. A small instance has to be a catalog a person can trust, or it has no reason to exist.

Governments have started to decide which models people may print. Large vendors have a matching incentive to keep the public catalog safe, popular, and narrow. I will sit here and accept that I will only be allowed to print flexi-dragons in the year 2040. I believe you shouldn't be limited to print what others deem as appropriate or "safe".

The shape I want is closer to people trading files than to another marketplace. You publish what you choose to publish. Copies live on more than one instance, so one deletion is not the end of the file. An operator who wants no public presence keeps the instance to themselves. Federation is how those instances stay coupled: two sites can see each other, and neither site becomes the landlord of the hobby. What you do with your models is your business. It is not mine, not Bambu Lab's, not Thingiverse's, not Cults3D's, not Prusa's, and not a government's. Federation was inspired by Cydia and the Jailbreak community. Where you add "sources" for more tweaks, themes, and apps. Similar concept here. The plugin marketplace (which is still in development at the time of writing this) was also inspired by the jailbreak community.

I am the only developer. I have tried to recruit. I have offered to pay for features I wanted built. People who care about self-hosting, 3D printing, and software engineering, all at once, are rare. I have not found that group. I knew the project was large when I started. I have been overwhelmed, and I still am. Polybucket exists because it fixes a problem I have. I hope it fixes the same problem for other people.

## Decision

Polybucket is a self-hosted 3D model repository. The person who runs an instance owns the application, the database, and the files.

These properties belong to the decision:

1. An instance can stay private. Public browsing is a choice the operator makes.
2. Federation connects instances that opt in. There is no Polybucket-operated catalog that every site must join.
3. The product is a library a person can browse: upload, preview, search, accounts, and moderation.
4. Creators keep authority over their own work. Taking a design down and charging for it are legitimate. Polybucket keeps a community in possession of a copy it was given, under the terms it was given, after a hosted site drops that copy or puts it behind a new gate.
5. Security is a requirement. An archive that can hold models large sites refuse is a target. Build it as carefully as one developer knows how, and leave room for people to gather and publish their own work.

## Alternatives Considered

### Stay on hosted marketplaces

Thingiverse at the start. MakerWorld, Printables, and Cults3D since.

- Pros: an audience, discovery, and no server to run.
- Cons: one operator can remove a model. Another site can sell a copy. Catalog bugs and content policy belong to the vendor. The archive leaves when you leave the vendor.
- Rejected because this is the failure that started the project.

### A personal folder tree or a NAS share

- Pros: the bytes stay on hardware you own. No platform terms.
- Cons: no shared catalog. No preview. No license or remix data another person can use. The organization dies with the person who invented it. Friends may refuse the long-term storage.
- Rejected because it keeps files and loses the library.

### One public Polybucket site, run as the next marketplace

- Pros: one community is easier to find. No federation protocol to design.
- Cons: the operator becomes the landlord this project is leaving. Takedowns, payment policy, and legal pressure land on one database. A private circle has to trust that operator with everything.
- Rejected because private instances plus opt-in federation keep people in contact without a central host.

### File sync only, with no website

- Pros: fewer moving parts. Many holders make a total takedown harder.
- Cons: the need in 2020 was a site a person can open, search, and preview. Sync alone cannot moderate a shared collection or let someone browse what you chose to publish.
- Rejected as the product. Many independent copies remain the goal. Federation is how Polybucket pursues that goal.

### Wait for a team, or adopt an existing self-hosted project

- Pros: shared maintenance. The project can outlive one person.
- Cons: paid outreach did not find collaborators with the three skills this work needs. I did not find an existing self-hosted project that was this library.
- Rejected as a blocker. Accepted as a constraint: one maintainer, a large surface, slow progress.

## Consequences

- Operators take the work hosted sites hide: backups, upgrades, moderation, and abuse. That work is the price of owning the files.
- A model can vanish from one instance and remain on another. That outcome is intentional. Each copy still follows the license under which it was received. This project is not a way to pull paid work off a creator who never released it.
- Private mode and opt-in federation are load-bearing. A feature that requires every instance to be public, or that reports every instance to a directory I operate, conflicts with this record.
- Later records (storage, authentication, the federation protocol, plugins) serve this one. When a design makes a central marketplace easier and a private instance harder, this record wins.
- Hosted platforms will keep shipping defects, and some of those defects come from scale. Useful Polybucket instances are ones a person can operate. Copying a vendor's architecture is not a goal.
- The bus factor is one. This record exists so the next contributor can see the purpose without having been here in 2020. Recruiting stays welcome. One maintainer does not shrink the purpose down to a folder browser.
- V1 is the first cut that matches this decision in public: Docker Compose, a setup wizard, browser preview, accounts, moderation, plugins, and federation. Shipping that baseline does not move the purpose.
