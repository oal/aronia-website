**Assets** is the media library for images, video, audio, and documents, showing the shared draft, or the changeset you're working in. For how assets are stored and transformed, see [Media and image transforms](aronia:$media).

:::adminShot{shot=media pins="upload filters view status"}
1. **Upload files:** or drop files anywhere on the page, with upload and create permission. When the asset type is limited to several sites and no site is selected, the upload asks which site to use before creating the entry, and you can cancel there. Read-only users see the library without them.
2. **Filters:** by asset type (when the model has more than one), media, and status, or only what you edited, plus a Deleted filter and search by title or alt text.
3. **Grid or list:** the list shows each file's dimensions and size when the file has them (a dash otherwise), and its last edit.
4. **Status:** whether the asset is published, has unpublished changes, or is a draft.
:::

The list view keeps a small thumbnail beside each file's details for raster images. Other files show an icon with the file's extension instead:

:::adminShot{shot=media-list pins="list"}
1. **List:** each file's dimensions and size when the file has them (a dash otherwise), status, and last edit.
:::

## Alt text and focal points

Opening an asset opens it in the editor like any other entry. You can edit the fields its type declares: for example, a built-in image has localized alt text and caption, video and audio have title and caption, and files have title and description. Set its **focal point** on a raster image so cover crops keep the subject in frame.

:::adminShot{shot=asset pins="altText focal"}
1. **Alt text:** describes the image for people who can't see it, in each language.
2. **Focal point:** drag it (or use the arrow keys) to the part of the raster image that must stay in cover crops.
:::

## Where used

"Where used" lives in the asset editor's Details tab, showing the current layer: published and shared-draft references, plus those in the changeset you're working in. Use it as guidance before replacing or deleting an asset. The list itself does not block either, but deleting an asset is refused while published content requires it.
