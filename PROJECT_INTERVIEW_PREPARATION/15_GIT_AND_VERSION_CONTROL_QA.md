# GIT AND VERSION CONTROL

<a id="q15-1"></a>

## Q15-1

### Question

What does the Git graph show about development and release history?

### Difficulty

Intermediate

### Concept

Branch ancestry provides stronger scope evidence than a project README.

### Detailed Answer

The develop ref includes the reviewed-donor feature. The Azure/Vercel deployment ref excludes it but contains CI and hosting configuration. Feature and milestone refs show incremental auth, workflows and AI additions. Author fields establish Git identity only.

### Project Implementation

Use the archived deployment report and compare the two ref trees. Its linked source establishes the audited HEAD.

### Source Code Reference

[archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md) · [archive/METRICS_AND_EVIDENCE.md](archive/METRICS_AND_EVIDENCE.md)

### Why This Approach?

Branch-aware analysis keeps interview claims accurate for both implementation and shipped configuration.

### Alternatives

A trunk-based workflow can simplify parity if feature flags and staged rollout are mature.

### Real-World Scenario

An endpoint exists locally but is missing on the documented deployment branch.

### Follow-up Questions

Does an author name establish personal ownership?

Confirm the identity and use the relevant diff before making a first-person claim.

### Interview-Ready Answer

I distinguish what exists on develop from what is configured on the release branch and use commit evidence for attribution.

---

<a id="q15-2"></a>

## Q15-2

### Question

How would you prevent a documentation-only branch from staging unrelated work?

### Difficulty

Advanced

### Concept

The index and working tree have different purposes during a commit.

### Detailed Answer

Inspect tracked and untracked changes, stage explicit documentation paths, then review the complete cached diff and cached path list. Keep unrelated local files outside the index. A new remote ref should be published without force.

### Project Implementation

The archived audit records pre-existing local artifacts and branch history. The documentation branch isolates analysis updates.

### Source Code Reference

[archive/PROJECT_OVERVIEW.md](archive/PROJECT_OVERVIEW.md) · [archive/DEVOPS_AND_DEPLOYMENT.md](archive/DEVOPS_AND_DEPLOYMENT.md)

### Why This Approach?

Explicit staging makes the commit reviewable and preserves local work.

### Alternatives

A separate worktree or clone can isolate an already-staged change set but adds setup and can make untracked docs harder to locate.

### Real-World Scenario

An unrelated schema draft appears in git status before the commit.

### Follow-up Questions

What if the remote branch exists?

Inspect ancestry and content. Integrate compatible changes or report the conflict without overwriting it.

### Interview-Ready Answer

I stage paths intentionally, review the index independently of the worktree, and publish a dedicated branch.
