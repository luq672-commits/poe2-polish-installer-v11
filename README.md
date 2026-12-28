# PoE2 PL/EN V11 installer source
Windows x64, .NET Framework 4.8. No third-party build dependency. Download the source archive and extract it. From Windows PowerShell in this directory run:

    .\build.ps1

Alternatively create the release directory and run the csc.exe command from build.ps1 directly. Output is release/PoE2-PL-EN-V11.exe. Compilation does not require the game. SHA256.txt lists the uploaded release hashes. The legacy compiler generates new assembly identifiers and timestamps on rebuild.

Setup.cs contains all installer code. pl.gz is the embedded translation delta, not executable code. It is a gzip stream of little-endian records. The Build method reads the header, source bundle names and ranges, hashes and copy/skip/insert operations, followed by two SHA-256 reference digests. The installer uses the existing game Oodle DLL after checking its hash. It creates Bundles2/PoE2PL11/0.bundle.bin and original.index.bak and replaces Bundles2/_.index.bin for Steam build 27643583. Restore is available from the same UI.
