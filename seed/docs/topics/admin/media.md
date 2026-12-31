**Media**, under **Also on the site** in the panel, is the library of images, video, audio, and documents. It shows the draft, or the request you're working in. For how assets are stored and transformed, see [Media and image transforms](aronia:$media).

:::adminShot{shot=media pins="upload filters view status"}
1. **Upload files:** or drop files anywhere on the page, with upload and create permission. When the asset type is limited to several sites and no site is selected, the upload asks which site to use, and you can cancel there.
2. **Search and filters:** in the panel, by title or alt text, kind of file, status, and what you edited, plus **Deleted**.
3. **Grid or list:** the list shows each file's dimensions and size when the file has them (a dash otherwise), and its last edit.
4. **Status:** whether the file is published, has unpublished changes, or is a draft.
:::

The list view keeps a small thumbnail beside each file's details for raster images. Other files show an icon with the file's extension instead:

:::adminShot{shot=media-list pins="list"}
1. **List:** each file's dimensions and size when the file has them (a dash otherwise), status, and last edit.
:::

## Alt text and focal points

Open a file to see it large on the stage, with its fields in the drawer beside it. You can edit the fields its type declares: for example, a built-in image has localized alt text and caption, video and audio have title and caption, and files have title and description. Set the **focal point** on a raster image so cover crops keep the subject in frame.

If a picture is only decoration, tick **Decorative picture** in its fields, or beside its alt text when it is used in a field. A decorative picture needs no description: the publish reminder skips it, and front ends render it with `alt=""`, so any alt text it still has is not read out.

:::adminShot{shot=asset pins="altText focal publish"}
1. **Alt text:** describes the image for people who can't see it, in each language.
2. **Focal point:** drag it (or use the arrow keys) to the part of the raster image that must stay in cover crops.
3. **The main action:** says that there is nothing to publish, or publishes your edits.
:::

## Video and audio

Opening a video or audio file shows it on the stage with the browser's own controls. Nothing starts by itself.

- **Seeking:** works in long files. The player asks `uploads.link` for a short-lived signed address, and the content endpoint answers `Range` requests with `206 Partial Content`.
- **An unsupported format:** says so and offers **Download**. A video with no picture (sound only, or a codec the browser cannot show) keeps its controls and adds a note with **Download**.
- **Leaving view:** the player pauses when it leaves view or the stage is hidden.
- **The signed address:** works until the end of the next hour, for that one file only. Signing out does not end an address already given.

## Choose a picture for a field

**Choose from Media…** in a field opens the library over the editor. Choose a picture, then **Use picture** in the bar. You can upload a file there too. Write the alt text beside the picture, or tick **Decorative picture** if it is only decoration. Both belong to the picture, so they apply everywhere the picture is used, and the admin says in how many places that is.

A field whose picture or file was deleted says so, and offers another.

## Where used

**Where used**, in the drawer's **Details** tab, lists the entries that use the file: published ones and drafts, plus those in the request you're working in.

Before you delete or unpublish a file, the admin says [where it is used and what happens there](aronia:$admin-content#unpublish-or-delete). Deleting is refused while published content requires the file.
