# Database backups

While the app runs, [Litestream](https://litestream.io) copies the SQLite database to a private Cloudflare R2 bucket. A change reaches the bucket within about 10 seconds, and copies are kept for 30 days. Backups are **off** until the secrets below are set.

The copies hold account data and sign-in keys. Keep the bucket private.

## Set up (maintainer)

1. In Cloudflare, open **R2** and create a bucket, for example `workout-tracker-backups`. Leave public access off.
2. Create an R2 API token with **Object Read & Write**, limited to that bucket. Keep the page open: it shows the access key ID, the secret access key and the S3 endpoint.
3. Add them to Fly.io. This restarts the app. Type the values in your own terminal; never commit them or paste them into a chat. The leading space keeps the command out of shell history in most shells.

   ```bash
    fly secrets set --app workout-tracker-staging LITESTREAM_BUCKET=workout-tracker-backups LITESTREAM_ENDPOINT=https://<account-id>.r2.cloudflarestorage.com LITESTREAM_ACCESS_KEY_ID=<key-id> LITESTREAM_SECRET_ACCESS_KEY=<secret>
   ```

4. Open the site once to wake it, then check `fly logs --app workout-tracker-staging`. You should see `replicating to` and no `level=ERROR` lines. The bucket should now hold files under `database/`.

## Restore

### The volume was lost or replaced

Nothing to do. When the app starts and there is no database, it downloads the latest copy first. If it can't reach the bucket, it doesn't start, so it never replaces your data with an empty database.

### The data is wrong and you want an earlier copy

1. Wake the site, then open a shell on the machine:

   ```bash
   fly ssh console --app workout-tracker-staging
   ```

2. Restore to a new file, picking a time before the problem (UTC):

   ```bash
   litestream restore -config /etc/litestream.yml -timestamp 2026-01-31T12:00:00Z -o /data/restored.db /data/workouttracker.db
   ```

3. Swap the files, keeping the old ones:

   ```bash
   cd /data && mkdir old && mv workouttracker.db* .workouttracker.db-litestream old/ && mv restored.db workouttracker.db && chown --reference=old/workouttracker.db workouttracker.db
   ```

4. Leave the shell and restart straight away. Anything saved since the chosen time is lost.

   ```bash
   fly apps restart workout-tracker-staging
   ```

5. Check the site, then delete `/data/old`.

## Try a restore on your computer

This downloads the latest copy without touching the site. It needs `brew install benbjohnson/litestream/litestream`, and the bucket's four values: the bucket name, the S3 endpoint (`https://<account-id>.r2.cloudflarestorage.com`, without the bucket name), and an access key ID and secret. Cloudflare shows a secret only once; if you don't have it, create a new R2 API token for the bucket (**Object Read** is enough) and delete it afterwards.

From the repository folder, run these one at a time. Each `read` waits for you to type a value; the secret isn't shown, and none of them goes into your shell history.

```bash
printf 'Bucket: '; read LITESTREAM_BUCKET
printf 'Endpoint: '; read LITESTREAM_ENDPOINT
printf 'Access key ID: '; read LITESTREAM_ACCESS_KEY_ID
printf 'Secret access key: '; stty -echo; read LITESTREAM_SECRET_ACCESS_KEY; stty echo; echo
export LITESTREAM_BUCKET LITESTREAM_ENDPOINT LITESTREAM_ACCESS_KEY_ID LITESTREAM_SECRET_ACCESS_KEY
DATABASE_PATH=restored.db litestream restore -config deploy/litestream.yml restored.db
sqlite3 restored.db "PRAGMA integrity_check"
```

The last command should print `ok`. The file holds real account data, so delete it (`rm restored.db*`) and close the terminal window, which clears the values.

Without the four values, `litestream restore` stops with "bucket required for s3 replica".

## Turning backups off

Run `fly secrets unset LITESTREAM_BUCKET --app workout-tracker-staging`. Copies already in the bucket stay until you delete them.
