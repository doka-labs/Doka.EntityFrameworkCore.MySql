# Verify a release

## Prerequisites

- `git` 2.34 or later, for SSH signature verification, with OpenSSH 8.8 or
  later.
- `gh` 2.81.0 or later, for `gh attestation verify`, `gh release verify` and
  `gh release verify-asset`.
- `dotnet` 10, for `dotnet nuget verify`.

Only public read access is needed; no account or token beyond an anonymous
`gh` is required for a public repository.

The checks prove different properties: the signed tag proves who released the
source, the provenance binds every artifact to the release workflow and the
commit, and the repository signature protects the copies that nuget.org
distributes. Passing one is not evidence for the others; a checksum alone
shows that bytes are unchanged, not who authorized them.

This guide applies to the releases published after `v11.0.0` on the 11.x
line and after `v10.7.0` on the 10.x line. `v11.0.0`, `v10.7.0` and earlier
releases have another asset set; verify them with
`docs/security/release-verification.md` of their signed tag. Releases before
10.1.0 have two packages, without `Doka.Caching.MySql`. A complete release
stays verifiable after its line ended or another release became Latest.

## Verify the source identity

The commands read the version from `VERSION`.

```sh
VERSION=10.7.1
git clone https://github.com/doka-labs/Doka.EntityFrameworkCore.MySql.git
cd Doka.EntityFrameworkCore.MySql
git fetch --tags origin
git show "v$VERSION^{commit}:.github/allowed_signers" > allowed_signers
git -c gpg.ssh.allowedSignersFile=allowed_signers verify-tag "v$VERSION"
```

Expected: `Good "git" signature for 54367198+kdominic89@users.noreply.github.com with ED25519 key SHA256:...`.
A key that is not in the list prints `No principal matched.` and the command
fails.

## Download the release assets

```sh
mkdir release && gh release download "v$VERSION" --repo doka-labs/Doka.EntityFrameworkCore.MySql --dir release
```

Expected: the three `.nupkg` and `.snupkg` files, their `.spdx.json` SBOMs,
`release-notes.md`, `symbol-probes.json` and `candidate.json`.

## Verify build provenance

| Expectation | Value |
| --- | --- |
| Source repository | `doka-labs/Doka.EntityFrameworkCore.MySql` |
| Workflow and builder identity | `doka-labs/workflows/.github/workflows/release-candidate.yml`, called by `.github/workflows/release-candidate.yml` |
| Tag | `v$VERSION` |
| Commit | the commit of the tag |

```sh
for asset in release/*.nupkg release/*.snupkg release/candidate.json; do
  gh attestation verify "$asset" -R doka-labs/Doka.EntityFrameworkCore.MySql \
    --signer-workflow doka-labs/workflows/.github/workflows/release-candidate.yml \
    --source-digest "$(git rev-parse "v$VERSION^{commit}")"
done
for package in release/*.nupkg; do
  gh attestation verify "$package" -R doka-labs/Doka.EntityFrameworkCore.MySql \
    --signer-workflow doka-labs/workflows/.github/workflows/release-candidate.yml \
    --predicate-type https://spdx.dev/Document/v2.2
done
```

Expected: `Verification succeeded!` for each asset.

## Verify the NuGet packages

```sh
mkdir nuget
for id in Doka.EntityFrameworkCore.MySql Doka.EntityFrameworkCore.MySql.NetTopologySuite \
  Doka.Caching.MySql; do
  curl --fail --location --output "nuget/$id.$VERSION.nupkg" \
    "https://www.nuget.org/api/v2/package/$id/$VERSION"
  dotnet nuget verify --all "nuget/$id.$VERSION.nupkg"
  unzip -p "nuget/$id.$VERSION.nupkg" "$id.nuspec" | grep '<repository'
done
```

Expected: `Successfully verified package` for each package, and a repository
element with `url="https://github.com/doka-labs/Doka.EntityFrameworkCore.MySql"` and
the commit of the tag as `commit`.

Run the signature check against the copies from nuget.org, not against the
packages of the GitHub release: those are the candidate bytes that were
attested before publication, and nuget.org adds its repository signature to
its own copy. A missing or untrusted signing or timestamp chain is a failure
to investigate, not a reason to turn the check off. The cache has its own
package, symbols and signature; a verified provider or spatial package does
not stand for it.

## Verify the GitHub release

```sh
gh release verify "v$VERSION" --repo doka-labs/Doka.EntityFrameworkCore.MySql
gh release view "v$VERSION" --repo doka-labs/Doka.EntityFrameworkCore.MySql --json isImmutable --jq .isImmutable
for asset in release/*; do gh release verify-asset "v$VERSION" "$asset" --repo doka-labs/Doka.EntityFrameworkCore.MySql; done
```

Expected: `Release v$VERSION verified!`, `true`, and a verified line for
each asset.

## Accept the release only when

- the tag carries a good signature of a key in `.github/allowed_signers` of
  its commit ([source identity](#verify-the-source-identity));
- every asset was downloaded from the release
  ([download](#download-the-release-assets));
- every package, symbol package and the manifest has provenance from the
  release workflow at the commit of the tag, and every package an SBOM
  ([build provenance](#verify-build-provenance));
- the packages on nuget.org carry a valid repository signature and name the
  repository and commit of the tag ([NuGet packages](#verify-the-nuget-packages));
- the release is immutable and holds exactly the verified assets
  ([GitHub release](#verify-the-github-release)).

## Primary sources

- [GitHub CLI: gh attestation verify](https://cli.github.com/manual/gh_attestation_verify)
- [GitHub CLI: gh release verify](https://cli.github.com/manual/gh_release_verify)
- [NuGet: dotnet nuget verify](https://learn.microsoft.com/dotnet/core/tools/dotnet-nuget-verify)
- [SLSA 1.2: Verifying artifacts](https://slsa.dev/spec/v1.2/verifying-artifacts)
