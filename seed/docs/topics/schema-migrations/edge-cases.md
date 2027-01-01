This guide covers the less common schema changes that need more than one deploy or an extra attribute: reusing a key from a renamed field, merging plain object classes, renaming a removed component type, and retiring a field that new content still needs. Read [Schema migrations](aronia:$schema-migrations) first for expand/contract, renames, retirements, and how schema plans apply.

## Reusing a renamed field's key

You can give a renamed field's old key to a new field, but do it in a later deploy than the rename. Suppose `by` was renamed to `writer`, and you now add a new `by`.

### In a later deploy

Values stored under `by` before that deploy still belong to `writer` in published content, drafts, and restored versions. The new `by` starts empty. This holds whether you keep `[RenamedFrom("by")]` on `writer` or remove it. The old key stops working as an alias, because it is now a field of its own.

### In the same deploy as the rename

Stored data cannot tell the two fields apart, so the plan refuses this change with an `unsupported` step even when no values are stored. Deploy the rename first, then add the new `by` field in a later deploy. Every environment must apply both deploys in order; skipping straight to the second model is also refused.

The same refusal applies when a new field's `[RenamedFrom]` points to a field that still exists. If `by` is still the same field, remove `[RenamedFrom]` from `writer`.

Fields inside components and plain objects follow the same rule. Component type keys behave differently: the plan applies, but stored components stay with the renamed type and the new type that takes the old key starts empty, as with renamed fields. Deploy the rename first.

### Enum members

A renamed enum member's old key can also go to a new member in a later deploy: values stored before that deploy still read as the renamed member. In the same deploy as the rename, stored values stay with the old key, and the renamed member starts with none. The plan step says so and tells you to deploy the rename first.

If you later remove the new member, remove `[RenamedFrom]` from the renamed one first, or in the same deploy. While the attribute still names the key, the new member's values become the renamed member's. The plan shows this as a `rename` step.

A field can also move to another enum. Its older values keep the meaning they had in the enum the field used when they were stored.

## Merging plain object classes

Two plain object classes merge when you replace both with a single class, or when a field switches to a class that another field already uses. Because stored versions do not record which class wrote them, every shared key must have the same history in both classes:

- Each shared key must refer to the same field (or a removed field) in both classes.
- If a key was reused, both classes must have reused it in the same deploy.
- Enum member keys in any shared field must follow the same rules.

Suppose `Button` renamed `label` to `text`, while `LinkItem` still has its own `label`. Moving a field from `Button` to `LinkItem` would read old button texts as link labels. The plan refuses this merge with an `unsupported` step that names the classes and the key, even when no values are stored.

Renaming a field first does not help, because versions keep the old key. Instead, keep the old class on its field, add a new field of the other class, move the values with a [content migration](aronia:$content-migrations), then retire the old field.

## Renaming a removed component type

Embedded components of a removed component type stay in their entries. If you add the component type back later, those components belong to it again.

If you replaced a component type without `[RenamedFrom]`, you can add `[RenamedFrom("oldKey")]` with the removed type's last key in a later deploy. Stored components then become the new type, and the plan updates drafts and published documents.

In either case, stored values for fields the type no longer has are pruned as a destructive step.

While stored components of the removed type exist, the plan refuses the rename with an `unsupported` step if:

- Either type has ever had a field renamed, removed, or its key reused.
- A field shared by both types has a different kind, plain object class, or enum.
- An enum member's key in one of their fields was given to another member while the model had the type.
- The type was removed by an older Aronia version that did not record its fields.

When the rename is refused, bring the removed type back without `[RenamedFrom]` and move its components with a [content migration](aronia:$content-migrations).

## Retired fields that are still needed

Nobody can set a retired field. That matters when new content needs its value for something else:

| Retired field | What it blocks |
|---|---|
| A field the page's route pattern uses | Publishing any page without a value, which includes every new page |
| A field the route pattern takes from a referenced entry | Publishing pages that refer to an entry without a value, which includes every new entry of that type |
| The reference a collection is mounted by (`.MountedAt`) | Publishing the collection's pages in a site where the reference is empty |
| A singleton's `Key` | Creating a new entry of the type |

Nobody can create an entry of a retired type either, so retiring a whole type can block pages of another type:

| Retired type | What it blocks |
|---|---|
| The settings type a collection is mounted by (`.MountedAt<T>`) | Publishing the collection's pages in a site without published settings |
| Every page type the mount can point to | Publishing the collection's pages in a site without such a page. Only when every type it can point to is retired, so there is no warning otherwise |
| Every type a route segment's reference can point to | Publishing pages without a published entry to refer to. If one of the types is not retired, pages can still use it, so there is no warning |

The build warns about both cases with `ARN0040`, and the plan step's description reports the same warning. Remove the field, mount, or segment from the route pattern first (old URLs redirect automatically), then retire it.

This is a warning because entries that already have a value can still publish. If retiring it is intentional (for example, to close a collection to new pages), add `ARN0040` to `NoWarn` in the model project. Because the starter project treats warnings as errors, the build fails until you change the route or suppress the warning.
