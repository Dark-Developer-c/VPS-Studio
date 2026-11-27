# Architecture notes

## Layers

- `Views/`: Avalonia windows and the main application workspace.
- `Models/`: server profiles, secrets, remote directory entries and open editor documents.
- `Services/ProfileStore.cs`: non-secret profile metadata persistence.
- `Services/DpapiSecretStore.cs`: per-Windows-user encrypted credential persistence.
- `Services/SshSession.cs`: SSH authentication, pinned host-key validation, SFTP client and pseudo-terminal shell.
- `Services/TextFileCodec.cs`: text encoding/BOM and newline detection and preservation.

## Security decisions

- A new server host key is rejected on the first attempt. The user must verify and accept the SHA-256 fingerprint, which is then pinned to the profile.
- A changed pinned host key is rejected. There is intentionally no automatic trust-on-change behavior.
- Credentials are encrypted by Windows DPAPI in `CurrentUser` scope.
- The application runs with the current user's privileges (`asInvoker`) and never requests elevation.

## Threading

SSH connection establishment and SFTP directory/file operations are moved off the UI thread. Shell output is read in a background task and appended to the UI through Avalonia's dispatcher. The initial SFTP client is used sequentially; do not start concurrent operations against it without introducing a serialized command queue.

## Editor model

Each open remote document stores its absolute remote path, text editor, detected encoding, original newline convention and BOM state. The document is encoded back into its original representation on save.
